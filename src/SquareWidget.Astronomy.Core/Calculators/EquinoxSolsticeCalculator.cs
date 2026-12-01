using System;
using System.Collections.Generic;
using SquareWidget.Astronomy.Core.Models;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Calculators
{
    /// <summary>
    /// Calculates equinoxes and solstices using the Meeus seasonal-event polynomials
    /// and periodic corrections.
    /// </summary>
    public static class EquinoxSolsticeCalculator
    {
        private const double J2000 = 2451545.0;
        private const double SecondsPerDay = 86400.0;

        private static readonly double[] PeriodicAmplitudes =
        {
            485, 203, 199, 182, 156, 136, 77, 74, 70, 58, 52, 50,
            45, 44, 29, 18, 17, 16, 14, 12, 12, 12, 9, 8
        };

        private static readonly double[] PeriodicPhases =
        {
            324.96, 337.23, 342.08, 27.85, 73.14, 171.52, 222.54, 296.72,
            243.58, 119.81, 297.17, 21.02, 247.54, 325.15, 60.93, 155.12,
            288.79, 198.04, 199.76, 95.39, 287.11, 320.81, 227.73, 15.45
        };

        private static readonly double[] PeriodicRates =
        {
            1934.136, 32964.467, 20.186, 445267.112, 45036.886, 22518.443,
            65928.934, 3034.906, 9037.513, 33718.147, 150.678, 2281.226,
            29929.562, 31555.956, 4443.417, 67555.328, 4562.452, 62894.029,
            31436.921, 14577.848, 31931.756, 34777.259, 1222.114, 16859.074
        };

        /// <summary>
        /// Calculates the four seasonal events in the specified calendar year.
        /// </summary>
        /// <param name="year">The calendar year, from -1000 through 3000.</param>
        /// <returns>The four events in chronological order.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// The year is outside the range supported by the Meeus seasonal-event polynomials.
        /// </exception>
        public static IReadOnlyList<SeasonalEvent> Calculate(int year)
        {
            if (year < -1000 || year > 3000)
            {
                throw new ArgumentOutOfRangeException(nameof(year), year, "Year must be between -1000 and 3000.");
            }

            var events = new List<SeasonalEvent>(4)
            {
                CalculateEvent(year, SeasonalEventType.VernalEquinox),
                CalculateEvent(year, SeasonalEventType.SummerSolstice),
                CalculateEvent(year, SeasonalEventType.AutumnalEquinox),
                CalculateEvent(year, SeasonalEventType.WinterSolstice)
            };

            return events;
        }

        /// <summary>
        /// Calculates seasonal events occurring within the inclusive moment range.
        /// </summary>
        /// <param name="start">The inclusive start moment.</param>
        /// <param name="end">The inclusive end moment.</param>
        /// <returns>Events in chronological order.</returns>
        /// <exception cref="ArgumentException">The end moment precedes the start moment.</exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// The range includes a year outside the supported polynomial range.
        /// </exception>
        public static IReadOnlyList<SeasonalEvent> Calculate(Moment start, Moment end)
        {
            if (end.JDE < start.JDE)
            {
                throw new ArgumentException("The end moment must not precede the start moment.", nameof(end));
            }

            var events = new List<SeasonalEvent>();
            for (int year = start.Year; ; year++)
            {
                foreach (SeasonalEvent seasonalEvent in Calculate(year))
                {
                    if (seasonalEvent.EventMoment.JDE >= start.JDE && seasonalEvent.EventMoment.JDE <= end.JDE)
                    {
                        events.Add(seasonalEvent);
                    }
                }

                if (year == end.Year)
                {
                    break;
                }
            }

            return events;
        }

        private static SeasonalEvent CalculateEvent(int year, SeasonalEventType type)
        {
            double jde0 = GetMeanJde(year, type);
            double t = (jde0 - J2000) / 36525.0;
            double w = (35999.373 * t - 2.47) * Math.PI / 180.0;
            double denominator = 1.0 + 0.0334 * Math.Cos(w) + 0.0007 * Math.Cos(2.0 * w);

            double periodicSum = 0;
            for (int i = 0; i < PeriodicAmplitudes.Length; i++)
            {
                double angle = (PeriodicPhases[i] + PeriodicRates[i] * t) * Math.PI / 180.0;
                periodicSum += PeriodicAmplitudes[i] * Math.Cos(angle);
            }

            double jdeTerrestrialTime = jde0 + (0.00001 * periodicSum / denominator);
            double deltaTDays = DeltaT.GetValue(year).TotalSeconds / SecondsPerDay;
            var moment = new Moment(jdeTerrestrialTime - deltaTDays);
            return new SeasonalEvent(type, moment);
        }

        private static double GetMeanJde(int year, SeasonalEventType type)
        {
            double y = year >= 1000 ? (year - 2000) / 1000.0 : year / 1000.0;
            double y2 = y * y;
            double y3 = y2 * y;
            double y4 = y3 * y;

            if (year >= 1000)
            {
                return type switch
                {
                    SeasonalEventType.VernalEquinox => 2451623.80984 + 365242.37404 * y + 0.05169 * y2 - 0.00411 * y3 - 0.00057 * y4,
                    SeasonalEventType.SummerSolstice => 2451716.56767 + 365241.62603 * y + 0.00325 * y2 + 0.00888 * y3 - 0.00030 * y4,
                    SeasonalEventType.AutumnalEquinox => 2451810.21715 + 365242.01767 * y - 0.11575 * y2 + 0.00337 * y3 + 0.00078 * y4,
                    SeasonalEventType.WinterSolstice => 2451900.05952 + 365242.74049 * y - 0.06223 * y2 - 0.00823 * y3 + 0.00032 * y4,
                    _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown seasonal event type.")
                };
            }

            return type switch
            {
                SeasonalEventType.VernalEquinox => 1721139.29189 + 365242.13740 * y + 0.06134 * y2 + 0.00111 * y3 - 0.00071 * y4,
                SeasonalEventType.SummerSolstice => 1721233.25401 + 365241.72562 * y - 0.05323 * y2 + 0.00907 * y3 + 0.00025 * y4,
                SeasonalEventType.AutumnalEquinox => 1721325.70455 + 365242.49558 * y - 0.11677 * y2 - 0.00297 * y3 + 0.00074 * y4,
                SeasonalEventType.WinterSolstice => 1721414.39987 + 365242.88257 * y - 0.00769 * y2 - 0.00933 * y3 - 0.00006 * y4,
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown seasonal event type.")
            };
        }
    }
}
