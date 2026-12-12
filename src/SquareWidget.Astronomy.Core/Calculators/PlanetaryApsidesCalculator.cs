using SquareWidget.Astronomy.Core.CelestialObjects.Planets;
using SquareWidget.Astronomy.Core.Models;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;
using System;
using System.Collections.Generic;
using System.Linq;
using Planet = SquareWidget.Astronomy.Core.CelestialObjects.Planets.Planet;

namespace SquareWidget.Astronomy.Core.Calculators
{
    /// <summary>
    /// Finds heliocentric perihelion and aphelion passages using the planetary ephemerides
    /// supplied by the library's VSOP87 series.
    /// </summary>
    public static class PlanetaryApsidesCalculator
    {
        private const double SamplesPerOrbit = 32.0;
        private const double MinimumSampleIntervalDays = 0.25;
        private const double MaximumSampleIntervalDays = 16.0;
        private const double RefinementToleranceDays = 1e-7;
        private const int MinimumRefinementIterations = 100;
        private const int MaximumRefinementIterations = 250;
        private const double GoldenRatioConjugate = 0.6180339887498948482;

        // Safe JDE bounds (~13 million years around J2000) to prevent large-magnitude
        // floating-point quantization and long index overflow.
        private const double MinimumSafeJde = -4.75e9;
        private const double MaximumSafeJde = 4.75e9;

        private readonly record struct ApsisCandidate(
            string PlanetName,
            PlanetaryApsideType Type,
            double PassageJde,
            Moment PassageMoment,
            double DistanceAu);

        private readonly record struct RefinedPoint(double Jde, double DistanceAu);

        /// <summary>
        /// Finds perihelion and aphelion passages for one planet in the inclusive moment range.
        /// </summary>
        /// <param name="planetName">Planet identifier from <see cref="PlanetName"/>.</param>
        /// <param name="start">Inclusive beginning of the search range.</param>
        /// <param name="end">Inclusive end of the search range.</param>
        /// <returns>Passages in chronological order.</returns>
        public static IReadOnlyList<PlanetaryApsidePassage> Calculate(string planetName, Moment start, Moment end) =>
            Calculate(new[] { planetName }, start, end);

        /// <summary>
        /// Finds perihelion and aphelion passages for each distinct planet in the inclusive moment range.
        /// </summary>
        /// <param name="planetNames">Planet identifiers from <see cref="PlanetName"/>.</param>
        /// <param name="start">Inclusive beginning of the search range.</param>
        /// <param name="end">Inclusive end of the search range.</param>
        /// <returns>Passages in chronological order.</returns>
        public static IReadOnlyList<PlanetaryApsidePassage> Calculate(IEnumerable<string> planetNames, Moment start, Moment end)
        {
            ArgumentNullException.ThrowIfNull(planetNames);

            double startJde = start.JDE;
            double endJde = end.JDE;
            if (!double.IsFinite(startJde) || !double.IsFinite(endJde) || endJde < startJde)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(end),
                    "The end moment must be finite and not earlier than the start moment.");
            }

            if (startJde < MinimumSafeJde || endJde > MaximumSafeJde)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(start),
                    $"The requested time range must lie within [{MinimumSafeJde}, {MaximumSafeJde}] JDE.");
            }

            Dictionary<(string PlanetName, double Jde), double> distanceCache = new();
            List<PlanetaryApsidePassage> passages = new();

            foreach (string planetName in planetNames.Distinct(StringComparer.Ordinal))
            {
                if (string.IsNullOrWhiteSpace(planetName))
                {
                    throw new ArgumentException("Planet names must not be null, empty, or whitespace.", nameof(planetNames));
                }

                FindPlanetApsides(planetName, startJde, endJde, distanceCache, passages);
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
            Dictionary<(string PlanetName, double Jde), double> distanceCache,
            List<PlanetaryApsidePassage> passages)
        {
            Planet referencePlanet = PlanetFactory.Create(planetName, new Moment(startJde));
            double orbitalPeriodDays = referencePlanet.OrbitalElements.P * Constants.JulianDaysPerYear;
            if (!double.IsFinite(orbitalPeriodDays) || orbitalPeriodDays <= 0.0)
            {
                throw new InvalidOperationException($"The orbital period for '{planetName}' must be finite and positive.");
            }

            double stepDays = ComputeStepDays(orbitalPeriodDays);

            double firstIndexValue = Math.Floor((startJde - stepDays - Constants.J2000) / stepDays);
            double lastIndexValue = Math.Ceiling((endJde + stepDays - Constants.J2000) / stepDays);
            if (firstIndexValue < long.MinValue || firstIndexValue > long.MaxValue ||
                lastIndexValue < long.MinValue || lastIndexValue > long.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(startJde), "The requested time range is too large to search.");
            }

            long firstIndex = (long)firstIndexValue;
            long lastIndex = (long)lastIndexValue;

            double previousJde = Constants.J2000 + (firstIndex * stepDays);
            double currentJde = Constants.J2000 + ((firstIndex + 1) * stepDays);

            double previousDistance = GetHeliocentricDistance(planetName, previousJde, distanceCache);
            double currentDistance = GetHeliocentricDistance(planetName, currentJde, distanceCache);

            List<ApsisCandidate> rawCandidates = new();

            for (long index = firstIndex + 2; index <= lastIndex; index++)
            {
                double nextJde = Constants.J2000 + (index * stepDays);
                double nextDistance = GetHeliocentricDistance(planetName, nextJde, distanceCache);

                if (currentDistance <= previousDistance && currentDistance < nextDistance)
                {
                    AddCandidate(
                        planetName,
                        currentJde - stepDays,
                        currentJde + stepDays,
                        isPerihelion: true,
                        distanceCache,
                        rawCandidates);
                }
                else if (currentDistance >= previousDistance && currentDistance > nextDistance)
                {
                    AddCandidate(
                        planetName,
                        currentJde - stepDays,
                        currentJde + stepDays,
                        isPerihelion: false,
                        distanceCache,
                        rawCandidates);
                }

                previousDistance = currentDistance;
                currentDistance = nextDistance;
                currentJde = nextJde;
            }

            double mergeWindowDays = Math.Max(0.5, stepDays * 0.75);
            foreach (ApsisCandidate candidate in DeduplicateCandidates(rawCandidates, mergeWindowDays))
            {
                // Moment has millisecond resolution; use its represented epoch for inclusive boundary checks.
                if (candidate.PassageMoment.JDE < startJde || candidate.PassageMoment.JDE > endJde)
                {
                    continue;
                }

                passages.Add(new PlanetaryApsidePassage(
                    candidate.PlanetName,
                    candidate.Type,
                    candidate.PassageMoment,
                    new AstronomicalUnits(candidate.DistanceAu)));
            }
        }

        private static double ComputeStepDays(double orbitalPeriodDays)
        {
            double rawStep = orbitalPeriodDays / SamplesPerOrbit;
            return Math.Clamp(rawStep, MinimumSampleIntervalDays, MaximumSampleIntervalDays);
        }

        private static int ComputeRefinementIterations(double bracketWidthDays)
        {
            if (bracketWidthDays <= RefinementToleranceDays)
            {
                return MinimumRefinementIterations;
            }

            double ratio = RefinementToleranceDays / bracketWidthDays;
            int neededIterations = (int)Math.Ceiling(Math.Log(ratio) / Math.Log(GoldenRatioConjugate)) + 8;
            return Math.Clamp(neededIterations, MinimumRefinementIterations, MaximumRefinementIterations);
        }

        private static double GetEffectiveTolerance(double midpointJde)
        {
            double magnitude = Math.Max(1.0, Math.Abs(midpointJde));
            double ulp = Math.BitIncrement(magnitude) - magnitude;
            return Math.Max(RefinementToleranceDays, ulp * 8.0);
        }

        private static void AddCandidate(
            string planetName,
            double lowerJde,
            double upperJde,
            bool isPerihelion,
            Dictionary<(string PlanetName, double Jde), double> distanceCache,
            List<ApsisCandidate> candidates)
        {
            RefinedPoint refined = RefineExtremum(planetName, lowerJde, upperJde, isPerihelion, distanceCache);
            Moment passageMoment = new(refined.Jde);
            PlanetaryApsideType type = isPerihelion ? PlanetaryApsideType.Perihelion : PlanetaryApsideType.Aphelion;

            candidates.Add(new ApsisCandidate(planetName, type, refined.Jde, passageMoment, refined.DistanceAu));
        }

        private static IEnumerable<ApsisCandidate> DeduplicateCandidates(
            List<ApsisCandidate> candidates,
            double mergeWindowDays)
        {
            if (candidates.Count <= 1)
            {
                return candidates;
            }

            List<ApsisCandidate> sorted = candidates
                .OrderBy(c => c.PassageJde)
                .ThenBy(c => c.Type)
                .ToList();

            List<ApsisCandidate> deduped = new(sorted.Count) { sorted[0] };

            for (int i = 1; i < sorted.Count; i++)
            {
                ApsisCandidate current = sorted[i];
                int lastIndex = deduped.Count - 1;
                ApsisCandidate previous = deduped[lastIndex];

                bool sameTypeWithinWindow =
                    previous.Type == current.Type &&
                    Math.Abs(current.PassageJde - previous.PassageJde) <= mergeWindowDays;

                if (!sameTypeWithinWindow)
                {
                    deduped.Add(current);
                    continue;
                }

                bool currentIsMoreExtreme = current.Type == PlanetaryApsideType.Perihelion
                    ? current.DistanceAu < previous.DistanceAu
                    : current.DistanceAu > previous.DistanceAu;

                if (currentIsMoreExtreme)
                {
                    deduped[lastIndex] = current;
                }
            }

            return deduped;
        }

        private static RefinedPoint RefineExtremum(
            string planetName,
            double lowerJde,
            double upperJde,
            bool findMinimum,
            Dictionary<(string PlanetName, double Jde), double> distanceCache)
        {
            double left = lowerJde;
            double right = upperJde;
            int maxIterations = ComputeRefinementIterations(Math.Abs(right - left));

            double first = right - GoldenRatioConjugate * (right - left);
            double second = left + GoldenRatioConjugate * (right - left);
            double firstDistance = GetHeliocentricDistance(planetName, first, distanceCache);
            double secondDistance = GetHeliocentricDistance(planetName, second, distanceCache);

            for (int iteration = 0; iteration < maxIterations; iteration++)
            {
                double effectiveTolerance = GetEffectiveTolerance(0.5 * (left + right));
                if (Math.Abs(right - left) <= effectiveTolerance)
                {
                    break;
                }

                bool moveLeft = findMinimum ? firstDistance > secondDistance : firstDistance < secondDistance;
                if (moveLeft)
                {
                    left = first;
                    first = second;
                    firstDistance = secondDistance;
                    second = left + GoldenRatioConjugate * (right - left);
                    secondDistance = GetHeliocentricDistance(planetName, second, distanceCache);
                }
                else
                {
                    right = second;
                    second = first;
                    secondDistance = firstDistance;
                    first = right - GoldenRatioConjugate * (right - left);
                    firstDistance = GetHeliocentricDistance(planetName, first, distanceCache);
                }
            }

            double midpoint = 0.5 * (left + right);
            double midpointDistance = GetHeliocentricDistance(planetName, midpoint, distanceCache);
            double leftDistance = GetHeliocentricDistance(planetName, left, distanceCache);
            double rightDistance = GetHeliocentricDistance(planetName, right, distanceCache);

            RefinedPoint best = new(first, firstDistance);
            RefinedPoint[] samplePoints =
            [
                new(second, secondDistance),
                new(midpoint, midpointDistance),
                new(left, leftDistance),
                new(right, rightDistance)
            ];

            foreach (RefinedPoint point in samplePoints)
            {
                bool isBetter = findMinimum
                    ? point.DistanceAu < best.DistanceAu
                    : point.DistanceAu > best.DistanceAu;

                if (isBetter)
                {
                    best = point;
                }
            }

            return best;
        }

        private static double GetHeliocentricDistance(
            string planetName,
            double jde,
            Dictionary<(string PlanetName, double Jde), double> distanceCache)
        {
            (string planetName, double jde) key = (planetName, jde);
            if (distanceCache.TryGetValue(key, out double cachedDistance))
            {
                return cachedDistance;
            }

            double distance = PlanetFactory.Create(planetName, new Moment(jde)).SphericalCoordinates.R;
            if (!double.IsFinite(distance) || distance <= 0.0)
            {
                throw new InvalidOperationException(
                    $"The heliocentric distance for '{planetName}' is not finite and positive at JD {jde}.");
            }

            distanceCache[key] = distance;
            return distance;
        }
    }
}