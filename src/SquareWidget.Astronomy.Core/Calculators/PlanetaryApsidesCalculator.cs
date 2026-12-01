using System;
using System.Collections.Generic;
using System.Linq;
using SquareWidget.Astronomy.Core.Models;
using SquareWidget.Astronomy.Core.Planets;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Calculators
{
    /// <summary>
    /// Finds heliocentric perihelion and aphelion passages using the planetary ephemerides
    /// supplied by the library's VSOP87 series.
    /// </summary>
    public static class PlanetaryApsidesCalculator
    {
        private const double SamplesPerOrbit = 32.0;
        private const double MaximumSampleIntervalDays = 16.0;
        private const double RefinementToleranceDays = 1e-7;
        private const int MaximumRefinementIterations = 100;

        /// <summary>
        /// Finds perihelion and aphelion passages for one planet in the inclusive moment range.
        /// </summary>
        /// <param name="planetName">Planet identifier from <see cref="PlanetName"/>.</param>
        /// <param name="start">Inclusive beginning of the search range.</param>
        /// <param name="end">Inclusive end of the search range.</param>
        /// <returns>Passages in chronological order.</returns>
        public static IReadOnlyList<PlanetaryApsidePassage> FindApsides(
            string planetName,
            Moment start,
            Moment end) => FindApsides(new[] { planetName }, start, end);

        /// <summary>
        /// Finds perihelion and aphelion passages for each distinct planet in the inclusive moment range.
        /// </summary>
        /// <param name="planetNames">Planet identifiers from <see cref="PlanetName"/>.</param>
        /// <param name="start">Inclusive beginning of the search range.</param>
        /// <param name="end">Inclusive end of the search range.</param>
        /// <returns>Passages in chronological order.</returns>
        public static IReadOnlyList<PlanetaryApsidePassage> FindApsides(
            IEnumerable<string> planetNames,
            Moment start,
            Moment end)
        {
            ArgumentNullException.ThrowIfNull(planetNames);

            double startJde = start.JDE;
            double endJde = end.JDE;
            if (!double.IsFinite(startJde) || !double.IsFinite(endJde) || endJde < startJde)
            {
                throw new ArgumentOutOfRangeException(nameof(end), "The end moment must be finite and not earlier than the start moment.");
            }

            List<PlanetaryApsidePassage> passages = new();
            foreach (string planetName in planetNames.Distinct(StringComparer.Ordinal))
            {
                if (string.IsNullOrWhiteSpace(planetName))
                {
                    throw new ArgumentException("Planet names must not be null, empty, or whitespace.", nameof(planetNames));
                }

                FindPlanetApsides(planetName, startJde, endJde, passages);
            }

            return passages
                .OrderBy(passage => passage.PassageMoment.JDE)
                .ThenBy(passage => passage.PlanetName, StringComparer.Ordinal)
                .ThenBy(passage => passage.Type)
                .ToArray();
        }

        private static void FindPlanetApsides(
            string planetName,
            double startJde,
            double endJde,
            List<PlanetaryApsidePassage> passages)
        {
            Planet referencePlanet = PlanetFactory.Create(planetName, new Moment(startJde));
            double orbitalPeriodDays = referencePlanet.OrbitalElements.P * Constants.JulianDaysPerYear;
            if (!double.IsFinite(orbitalPeriodDays) || orbitalPeriodDays <= 0.0)
            {
                throw new InvalidOperationException($"The orbital period for '{planetName}' must be finite and positive.");
            }

            double stepDays = Math.Min(MaximumSampleIntervalDays, orbitalPeriodDays / SamplesPerOrbit);
            double firstIndexValue = Math.Floor((startJde - stepDays - Constants.J2000) / stepDays);
            double lastIndexValue = Math.Ceiling((endJde + stepDays - Constants.J2000) / stepDays);
            if (firstIndexValue < long.MinValue
                || firstIndexValue > long.MaxValue
                || lastIndexValue < long.MinValue
                || lastIndexValue > long.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(startJde), "The requested time range is too large to search.");
            }

            long firstIndex = (long)firstIndexValue;
            long lastIndex = (long)lastIndexValue;

            double previousDistance = GetHeliocentricDistance(planetName, Constants.J2000 + (firstIndex * stepDays));
            double currentDistance = GetHeliocentricDistance(planetName, Constants.J2000 + ((firstIndex + 1) * stepDays));

            for (long index = firstIndex + 2; index <= lastIndex; index++)
            {
                double nextJde = Constants.J2000 + (index * stepDays);
                double nextDistance = GetHeliocentricDistance(planetName, nextJde);
                double currentJde = Constants.J2000 + ((index - 1) * stepDays);

                if (currentDistance <= previousDistance && currentDistance < nextDistance)
                {
                    AddRefinedPassage(
                        planetName,
                        currentJde - stepDays,
                        currentJde + stepDays,
                        startJde,
                        endJde,
                        isPerihelion: true,
                        passages);
                }
                else if (currentDistance >= previousDistance && currentDistance > nextDistance)
                {
                    AddRefinedPassage(
                        planetName,
                        currentJde - stepDays,
                        currentJde + stepDays,
                        startJde,
                        endJde,
                        isPerihelion: false,
                        passages);
                }

                previousDistance = currentDistance;
                currentDistance = nextDistance;
            }
        }

        private static void AddRefinedPassage(
            string planetName,
            double lowerJde,
            double upperJde,
            double startJde,
            double endJde,
            bool isPerihelion,
            List<PlanetaryApsidePassage> passages)
        {
            double passageJde = RefineExtremum(planetName, lowerJde, upperJde, isPerihelion);
            Moment passageMoment = new(passageJde);

            // Moment has millisecond resolution; use its represented epoch for inclusive boundary checks.
            if (passageMoment.JDE < startJde || passageMoment.JDE > endJde)
            {
                return;
            }

            double distance = GetHeliocentricDistance(planetName, passageJde);
            PlanetaryApsideType type = isPerihelion
                ? PlanetaryApsideType.Perihelion
                : PlanetaryApsideType.Aphelion;

            passages.Add(new PlanetaryApsidePassage(
                planetName,
                type,
                passageMoment,
                new AstronomicalUnits(distance)));
        }

        private static double RefineExtremum(
            string planetName,
            double lowerJde,
            double upperJde,
            bool findMinimum)
        {
            const double GoldenRatioConjugate = 0.6180339887498948482;

            double left = lowerJde;
            double right = upperJde;
            double first = right - GoldenRatioConjugate * (right - left);
            double second = left + GoldenRatioConjugate * (right - left);
            double firstDistance = GetHeliocentricDistance(planetName, first);
            double secondDistance = GetHeliocentricDistance(planetName, second);

            for (int iteration = 0;
                 iteration < MaximumRefinementIterations && right - left > RefinementToleranceDays;
                 iteration++)
            {
                bool moveLeft = findMinimum
                    ? firstDistance > secondDistance
                    : firstDistance < secondDistance;

                if (moveLeft)
                {
                    left = first;
                    first = second;
                    firstDistance = secondDistance;
                    second = left + GoldenRatioConjugate * (right - left);
                    secondDistance = GetHeliocentricDistance(planetName, second);
                }
                else
                {
                    right = second;
                    second = first;
                    secondDistance = firstDistance;
                    first = right - GoldenRatioConjugate * (right - left);
                    firstDistance = GetHeliocentricDistance(planetName, first);
                }
            }

            return (left + right) / 2.0;
        }

        private static double GetHeliocentricDistance(string planetName, double jde)
        {
            double distance = PlanetFactory.Create(planetName, new Moment(jde)).SphericalCoordinates.R;
            if (!double.IsFinite(distance) || distance <= 0.0)
            {
                throw new InvalidOperationException($"The heliocentric distance for '{planetName}' is not finite and positive at JD {jde}.");
            }

            return distance;
        }
    }
}
