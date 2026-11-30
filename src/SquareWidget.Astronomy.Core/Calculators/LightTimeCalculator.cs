using System;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Calculators
{
    /// <summary>
    /// Computes light travel times, light-time-retarded epochs (<c>t - tau</c>),
    /// and distances represented by those delays using the standard IAU/Gaussian
    /// light-time constant (<c>tau_A = 499.004786385 s / 86400 days</c>).
    /// </summary>
    public static class LightTimeCalculator
    {
        /// <summary>
        /// Computes one-way light travel time (<c>tau = distance * tau_A</c>) for a geometric distance in astronomical units.
        /// </summary>
        /// <param name="distance">Geometric distance, such as geocentric distance <c>Delta</c> or heliocentric distance <c>r</c>.</param>
        /// <returns>The light travel time corresponding to <paramref name="distance"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="distance"/> is negative or non-finite.</exception>
        public static LightTime CalculateLightTime(AstronomicalUnits distance)
        {
            ValidateDistance(distance, nameof(distance));
            return new LightTime(distance);
        }

        /// <summary>
        /// Computes the retarded emission/reflection epoch (<c>observationMoment - tau</c>)
        /// corresponding to an observation epoch and geometric distance.
        /// </summary>
        /// <param name="observationMoment">The observation epoch at which light arrives.</param>
        /// <param name="distance">Geometric distance used to determine the light-time delay <c>tau</c>.</param>
        /// <returns>The epoch at which light left or reflected off the body.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="distance"/> is negative or non-finite, or when
        /// <paramref name="observationMoment"/> has a non-finite Julian Ephemeris Date.
        /// </exception>
        public static Moment CalculateRetardedMoment(
            Moment observationMoment,
            AstronomicalUnits distance)
        {
            LightTime lightTime = CalculateLightTime(distance);
            if (!double.IsFinite(observationMoment.JDE))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(observationMoment),
                    "Observation moment must have a finite Julian Ephemeris Date.");
            }

            return new Moment(observationMoment.JDE - lightTime.TotalDays);
        }

        /// <summary>
        /// Computes the AU distance represented by the supplied one-way light-time delay.
        /// </summary>
        /// <remarks>
        /// Validates <paramref name="trueDistance"/> as a non-negative finite geometric distance,
        /// and computes apparent distance directly from <paramref name="lightTime"/> as
        /// <c>tau / tau_A</c> (where <c>tau</c> is in days and <c>tau_A</c> is in days per AU).
        /// </remarks>
        /// <param name="trueDistance">Associated true/geometric distance in astronomical units.</param>
        /// <param name="lightTime">Light travel time associated with the distance/geometry.</param>
        /// <returns>The light-time-adjusted apparent distance in astronomical units.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="trueDistance"/> is negative or non-finite, or when
        /// <paramref name="lightTime"/> is negative or non-finite.
        /// </exception>
        public static AstronomicalUnits CalculateApparentDistance(
            AstronomicalUnits trueDistance,
            LightTime lightTime)
        {
            ValidateDistance(trueDistance, nameof(trueDistance));
            double lightTimeDays = ValidateLightTime(lightTime, nameof(lightTime));

            return new AstronomicalUnits(lightTimeDays / LightTime.DaysPerAstronomicalUnit);
        }

        private static double ValidateDistance(AstronomicalUnits distance, string parameterName)
        {
            double value = distance;
            if (!double.IsFinite(value) || value < 0.0)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    "Distance must be finite and greater than or equal to zero.");
            }

            return value;
        }

        private static double ValidateLightTime(LightTime lightTime, string parameterName)
        {
            double lightTimeDays = lightTime.TotalDays;
            if (!double.IsFinite(lightTimeDays) || lightTimeDays < 0.0)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    "Light time must be finite and greater than or equal to zero.");
            }

            return lightTimeDays;
        }
    }
}