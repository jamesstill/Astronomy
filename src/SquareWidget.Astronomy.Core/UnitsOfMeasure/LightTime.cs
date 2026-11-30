using System;

namespace SquareWidget.Astronomy.Core.UnitsOfMeasure
{
    public readonly struct LightTime
    {
        public const double SecondsPerAstronomicalUnit = 499.004786385;
        public const double DaysPerAstronomicalUnit = SecondsPerAstronomicalUnit / 86400.0;

        private readonly TimeSpan value;

        public double TotalDays
        {
            get
            {
                return value.TotalDays;
            }
        }

        public double TotalSeconds => value.TotalSeconds;

        public static implicit operator TimeSpan(LightTime lt) => lt.value;

        /// <summary>
        /// Creates the one-way light travel time for a distance in astronomical units.
        /// </summary>
        /// <param name="distance">Geometric distance in astronomical units.</param>
        public LightTime(AstronomicalUnits distance)
        {
            value = TimeSpan.FromDays(DaysPerAstronomicalUnit * distance);
        }

        /// <summary>
        /// Two light times are considered equal if their TotalDays value
        /// is within a tolerance of 0.0000001.
        /// </summary>
        /// <param name="other"></param>
        /// <returns></returns>
        public bool Equals(LightTime other)
        {
            double tolerance = Math.Abs(TotalDays * 0.0000001);
            return Math.Abs(TotalDays - other.TotalDays) <= tolerance;
        }
    }
}
