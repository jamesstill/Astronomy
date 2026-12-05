using System;
using System.Collections.Generic;
using System.Linq;
using SquareWidget.Astronomy.Core.CelestialObjects.Moons;
using SquareWidget.Astronomy.Core.Models;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Calculators
{
    /// <summary>
    /// Finds lunar perigee and apogee passages using the Meeus lunar distance series.
    /// </summary>
    public static class LunarApsidesCalculator
    {
        private const double SampleIntervalDays = 1.0;
        private const double BoundaryPaddingDays = 2.0;
        private const double RefinementToleranceDays = 1e-6;
        private const int MaximumRefinementIterations = 64;
        private const double GoldenRatioConjugate = 0.6180339887498948482;

        private readonly record struct DistancePoint(double Jde, Moment Moment, double DistanceKilometers);

        /// <summary>
        /// Finds lunar perigee and apogee passages in the inclusive moment range, in chronological order.
        /// </summary>
        /// <param name="start">Inclusive beginning of the search range.</param>
        /// <param name="end">Inclusive end of the search range.</param>
        /// <returns>Passages in chronological order.</returns>
        public static IReadOnlyList<LunarApsidePassage> Calculate(Moment start, Moment end)
        {
            double startJde = start.JDE;
            double endJde = end.JDE;
            if (!double.IsFinite(startJde) || !double.IsFinite(endJde) || endJde < startJde)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(end),
                    "The end moment must be finite and not earlier than the start moment.");
            }

            double paddedStartJde = startJde - BoundaryPaddingDays;
            double searchEndJde = endJde + BoundaryPaddingDays;
            if (!double.IsFinite(paddedStartJde) || !double.IsFinite(searchEndJde))
            {
                throw new ArgumentOutOfRangeException(nameof(start), "The requested time range is too large to search.");
            }

            double searchStartJde = Constants.J2000
                + (Math.Floor((paddedStartJde - Constants.J2000) / SampleIntervalDays) * SampleIntervalDays);
            if (!double.IsFinite(searchStartJde)
                || searchStartJde + SampleIntervalDays <= searchStartJde
                || searchStartJde + (2.0 * SampleIntervalDays) <= searchStartJde + SampleIntervalDays)
            {
                throw new ArgumentOutOfRangeException(nameof(start), "The requested time range is too large to search.");
            }

            List<LunarApsidePassage> passages = new();
            DistancePoint previous = GetDistance(searchStartJde);
            DistancePoint current = GetDistance(searchStartJde + SampleIntervalDays);

            for (double nextJde = searchStartJde + (2.0 * SampleIntervalDays);
                 nextJde <= searchEndJde;
                 nextJde += SampleIntervalDays)
            {
                if (nextJde + SampleIntervalDays <= nextJde)
                {
                    throw new ArgumentOutOfRangeException(nameof(start), "The requested time range is too large to search.");
                }

                DistancePoint next = GetDistance(nextJde);

                if (current.DistanceKilometers <= previous.DistanceKilometers
                    && current.DistanceKilometers < next.DistanceKilometers)
                {
                    AddPassage(current.Jde - SampleIntervalDays, current.Jde + SampleIntervalDays, isPerigee: true, startJde, endJde, passages);
                }
                else if (current.DistanceKilometers >= previous.DistanceKilometers
                    && current.DistanceKilometers > next.DistanceKilometers)
                {
                    AddPassage(current.Jde - SampleIntervalDays, current.Jde + SampleIntervalDays, isPerigee: false, startJde, endJde, passages);
                }

                previous = current;
                current = next;
            }

            return passages
                .OrderBy(passage => passage.PassageMoment.JDE)
                .ToArray();
        }

        private static void AddPassage(
            double lowerJde,
            double upperJde,
            bool isPerigee,
            double startJde,
            double endJde,
            List<LunarApsidePassage> passages)
        {
            DistancePoint refined = RefineExtremum(lowerJde, upperJde, isPerigee);
            if (refined.Moment.JDE < startJde || refined.Moment.JDE > endJde)
            {
                return;
            }

            double distanceAu = refined.DistanceKilometers * 1000.0 / Constants.AstronomicalUnitMeters;
            passages.Add(new LunarApsidePassage(
                isPerigee ? LunarApsideType.Perigee : LunarApsideType.Apogee,
                refined.Moment,
                new AstronomicalUnits(distanceAu)));
        }

        private static DistancePoint RefineExtremum(double lowerJde, double upperJde, bool findMinimum)
        {
            double left = lowerJde;
            double right = upperJde;
            double firstJde = right - GoldenRatioConjugate * (right - left);
            double secondJde = left + GoldenRatioConjugate * (right - left);
            DistancePoint first = GetDistance(firstJde);
            DistancePoint second = GetDistance(secondJde);

            for (int iteration = 0; iteration < MaximumRefinementIterations; iteration++)
            {
                if (right - left <= RefinementToleranceDays)
                {
                    break;
                }

                bool moveLeft = findMinimum
                    ? first.DistanceKilometers > second.DistanceKilometers
                    : first.DistanceKilometers < second.DistanceKilometers;

                if (moveLeft)
                {
                    left = firstJde;
                    firstJde = secondJde;
                    first = second;
                    secondJde = left + GoldenRatioConjugate * (right - left);
                    second = GetDistance(secondJde);
                }
                else
                {
                    right = secondJde;
                    secondJde = firstJde;
                    second = first;
                    firstJde = right - GoldenRatioConjugate * (right - left);
                    first = GetDistance(firstJde);
                }
            }

            DistancePoint midpoint = GetDistance(0.5 * (left + right));
            DistancePoint[] candidates = { first, second, midpoint, GetDistance(left), GetDistance(right) };
            return findMinimum
                ? candidates.MinBy(point => point.DistanceKilometers)
                : candidates.MaxBy(point => point.DistanceKilometers);
        }

        private static DistancePoint GetDistance(double jde)
        {
            Moment moment = new(jde);
            double distanceKilometers = new Moon(moment).GeocentricDistanceKilometers;
            if (!double.IsFinite(distanceKilometers) || distanceKilometers <= 0.0)
            {
                throw new InvalidOperationException($"The geocentric lunar distance is not finite and positive at JD {jde}.");
            }

            return new DistancePoint(jde, moment, distanceKilometers);
        }
    }
}
