using System;
using SquareWidget.Astronomy.Core.Models;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Calculators
{
    /// <summary>
    /// Calculates geometric angles and bounds from the side lengths of the Sun-Earth-body triangle.
    /// The calculator is ephemeris-independent; callers supply all distances in astronomical units.
    /// </summary>
    public static class SolarSystemTriangleCalculator
    {
        private const double TriangleInequalityEpsilon = 1e-12;

        /// <summary>
        /// Calculates the three interior angles of the Sun-Earth-body triangle using the law of cosines.
        /// </summary>
        /// <param name="sunToBodyDistance">Sun-to-body side SB, in AU.</param>
        /// <param name="earthToBodyDistance">Earth-to-body side EB, in AU.</param>
        /// <param name="sunToEarthDistance">Sun-to-Earth side SE, in AU.</param>
        /// <returns>Interior angles at the Sun, Earth, and body, respectively.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// A side is non-finite or not positive, or the side lengths do not form a triangle.
        /// </exception>
        public static SolarSystemTriangleAngles CalculateInteriorAngles(
            AstronomicalUnits sunToBodyDistance,
            AstronomicalUnits earthToBodyDistance,
            AstronomicalUnits sunToEarthDistance)
        {
            (double sunToBody, double earthToBody, double sunToEarth) = ValidateTriangle(
                sunToBodyDistance,
                earthToBodyDistance,
                sunToEarthDistance);

            Degrees sunVertexAngle = CalculateAngle(sunToEarth, sunToBody, earthToBody);
            Degrees earthVertexAngle = CalculateAngle(sunToEarth, earthToBody, sunToBody);
            Degrees bodyVertexAngle = CalculateAngle(sunToBody, earthToBody, sunToEarth);

            return new SolarSystemTriangleAngles(sunVertexAngle, earthVertexAngle, bodyVertexAngle);
        }

        /// <summary>
        /// Calculates the angle at the Sun, ∠ESB, between the Earth and body directions.
        /// </summary>
        public static Degrees CalculateAngleAtSun(
            AstronomicalUnits sunToBodyDistance,
            AstronomicalUnits earthToBodyDistance,
            AstronomicalUnits sunToEarthDistance) =>
            CalculateInteriorAngles(sunToBodyDistance, earthToBodyDistance, sunToEarthDistance).SunVertexAngle;

        /// <summary>
        /// Calculates geocentric elongation, the angle at Earth ∠SEB between the Sun and body.
        /// </summary>
        public static Degrees CalculateGeocentricElongationAtEarth(
            AstronomicalUnits sunToBodyDistance,
            AstronomicalUnits earthToBodyDistance,
            AstronomicalUnits sunToEarthDistance) =>
            CalculateInteriorAngles(sunToBodyDistance, earthToBodyDistance, sunToEarthDistance).EarthVertexAngle;

        /// <summary>
        /// Calculates the phase angle at the body ∠SBE, between the Sun and Earth directions as seen from the body.
        /// </summary>
        public static Degrees CalculatePhaseAngleAtBody(
            AstronomicalUnits sunToBodyDistance,
            AstronomicalUnits earthToBodyDistance,
            AstronomicalUnits sunToEarthDistance) =>
            CalculateInteriorAngles(sunToBodyDistance, earthToBodyDistance, sunToEarthDistance).BodyVertexAngle;

        /// <summary>
        /// Calculates the maximum geocentric elongation of an inner body on a circular, coplanar orbit.
        /// This bound is asin(r/R) and requires the body's heliocentric radius r to be no greater than R.
        /// </summary>
        /// <param name="sunToBodyDistance">The body's heliocentric orbital radius r, in AU.</param>
        /// <param name="sunToEarthDistance">The Sun-Earth distance R, in AU.</param>
        /// <returns>The maximum geocentric elongation in degrees.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// A distance is non-finite or not positive, or the body radius exceeds the Sun-Earth distance.
        /// </exception>
        public static Degrees CalculateMaximumElongationForInnerBody(
            AstronomicalUnits sunToBodyDistance,
            AstronomicalUnits sunToEarthDistance)
        {
            double bodyRadius = ValidatePositiveFinite(sunToBodyDistance, nameof(sunToBodyDistance));
            double earthRadius = ValidatePositiveFinite(sunToEarthDistance, nameof(sunToEarthDistance));

            if (bodyRadius > earthRadius)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(sunToBodyDistance),
                    "An inner body's heliocentric radius must not exceed the Sun-Earth distance.");
            }

            double ratio = Math.Clamp(bodyRadius / earthRadius, 0.0, 1.0);
            return new Radians(Math.Asin(ratio)).ToDegrees();
        }

        /// <summary>
        /// Calculates the maximum phase angle of an outer body on a circular, coplanar orbit.
        /// This bound is asin(R/r) and requires the body's heliocentric radius r to be no less than R.
        /// </summary>
        /// <param name="sunToBodyDistance">The body's heliocentric orbital radius r, in AU.</param>
        /// <param name="sunToEarthDistance">The Sun-Earth distance R, in AU.</param>
        /// <returns>The maximum phase angle at the body in degrees.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// A distance is non-finite or not positive, or the body radius is less than the Sun-Earth distance.
        /// </exception>
        public static Degrees CalculateMaximumPhaseAngleForOuterBody(
            AstronomicalUnits sunToBodyDistance,
            AstronomicalUnits sunToEarthDistance)
        {
            double bodyRadius = ValidatePositiveFinite(sunToBodyDistance, nameof(sunToBodyDistance));
            double earthRadius = ValidatePositiveFinite(sunToEarthDistance, nameof(sunToEarthDistance));

            if (bodyRadius < earthRadius)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(sunToBodyDistance),
                    "An outer body's heliocentric radius must not be less than the Sun-Earth distance.");
            }

            double ratio = Math.Clamp(earthRadius / bodyRadius, 0.0, 1.0);
            return new Radians(Math.Asin(ratio)).ToDegrees();
        }

        /// <summary>
        /// Returns the absolute angular distance of a geocentric elongation from quadrature (90°).
        /// </summary>
        public static Degrees CalculateQuadratureOffset(Degrees geocentricElongation)
        {
            double elongation = ValidateGeocentricElongation(geocentricElongation);
            return new Degrees(Math.Abs(elongation - 90.0));
        }

        /// <summary>
        /// Returns the absolute angular distance of a geocentric elongation from opposition (180°).
        /// </summary>
        public static Degrees CalculateOppositionOffset(Degrees geocentricElongation)
        {
            double elongation = ValidateGeocentricElongation(geocentricElongation);
            return new Degrees(Math.Abs(180.0 - elongation));
        }

        /// <summary>
        /// Returns the angular distance of a geocentric elongation from conjunction (0°).
        /// </summary>
        public static Degrees CalculateConjunctionOffset(Degrees geocentricElongation)
        {
            double elongation = ValidateGeocentricElongation(geocentricElongation);
            return new Degrees(elongation);
        }

        /// <summary>
        /// Determines whether a geocentric elongation is within the specified tolerance of quadrature (90°).
        /// </summary>
        public static bool IsNearQuadrature(Degrees geocentricElongation, Degrees tolerance) =>
            IsNearConfiguration(CalculateQuadratureOffset(geocentricElongation), tolerance);

        /// <summary>
        /// Determines whether a geocentric elongation is within the specified tolerance of opposition (180°).
        /// </summary>
        public static bool IsNearOpposition(Degrees geocentricElongation, Degrees tolerance) =>
            IsNearConfiguration(CalculateOppositionOffset(geocentricElongation), tolerance);

        /// <summary>
        /// Determines whether a geocentric elongation is within the specified tolerance of conjunction (0°).
        /// </summary>
        public static bool IsNearConjunction(Degrees geocentricElongation, Degrees tolerance) =>
            IsNearConfiguration(CalculateConjunctionOffset(geocentricElongation), tolerance);

        private static (double SunToBody, double EarthToBody, double SunToEarth) ValidateTriangle(
            AstronomicalUnits sunToBodyDistance,
            AstronomicalUnits earthToBodyDistance,
            AstronomicalUnits sunToEarthDistance)
        {
            double sunToBody = ValidatePositiveFinite(sunToBodyDistance, nameof(sunToBodyDistance));
            double earthToBody = ValidatePositiveFinite(earthToBodyDistance, nameof(earthToBodyDistance));
            double sunToEarth = ValidatePositiveFinite(sunToEarthDistance, nameof(sunToEarthDistance));

            double largest = Math.Max(sunToBody, Math.Max(earthToBody, sunToEarth));
            double smallest = Math.Min(sunToBody, Math.Min(earthToBody, sunToEarth));
            double middle = Math.Max(
                Math.Min(sunToBody, earthToBody),
                Math.Min(Math.Max(sunToBody, earthToBody), sunToEarth));

            if (largest - middle > smallest + TriangleInequalityEpsilon)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(earthToBodyDistance),
                    "The three distances must satisfy the triangle inequalities.");
            }

            return (sunToBody, earthToBody, sunToEarth);
        }

        private static Degrees CalculateAngle(double firstAdjacentSide, double secondAdjacentSide, double oppositeSide)
        {
            double denominator = 2.0 * firstAdjacentSide * secondAdjacentSide;
            double cosine =
                (firstAdjacentSide * firstAdjacentSide
                 + secondAdjacentSide * secondAdjacentSide
                 - oppositeSide * oppositeSide) / denominator;

            if (!double.IsFinite(cosine))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(oppositeSide),
                    "The side lengths cannot be represented accurately enough to calculate an angle.");
            }

            cosine = Math.Clamp(cosine, -1.0, 1.0);
            return new Radians(Math.Acos(cosine)).ToDegrees();
        }

        private static double ValidatePositiveFinite(AstronomicalUnits distance, string parameterName)
        {
            double value = distance;
            if (!double.IsFinite(value) || value <= 0.0)
            {
                throw new ArgumentOutOfRangeException(parameterName, "Distance must be finite and greater than zero.");
            }

            return value;
        }

        private static double ValidateGeocentricElongation(Degrees geocentricElongation)
        {
            double value = geocentricElongation;
            if (!double.IsFinite(value) || value < 0.0 || value > 180.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(geocentricElongation),
                    "Geocentric elongation must be finite and between 0 and 180 degrees.");
            }

            return value;
        }

        private static bool IsNearConfiguration(Degrees offset, Degrees tolerance)
        {
            double toleranceDegrees = tolerance;
            if (!double.IsFinite(toleranceDegrees) || toleranceDegrees < 0.0 || toleranceDegrees > 180.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(tolerance),
                    "Angular tolerance must be finite and between 0 and 180 degrees.");
            }

            return offset <= toleranceDegrees;
        }
    }
}