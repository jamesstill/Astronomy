using System;
using SquareWidget.Astronomy.Core.CelestialObjects.Stars;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Calculators
{
    /// <summary>
    /// Calculates the position angle of the midpoint of the illuminated limb of the Moon or a planet.
    /// Angles are measured eastward from celestial north in the range [0°, 360°).
    /// </summary>
    public static class BrightLimbCalculator
    {
        private const double DegreesToRadians = Math.PI / 180.0;
        private const double RadiansToDegrees = 180.0 / Math.PI;
        private const double DegeneracyEpsilon = 1e-12;

        /// <summary>
        /// Calculates the equatorial bright-limb position angle using the Meeus equatorial formulation.
        /// </summary>
        /// <param name="bodyCoordinates">Apparent equatorial coordinates of the Moon or planet.</param>
        /// <param name="sunCoordinates">Apparent equatorial coordinates of the Sun.</param>
        /// <returns>
        /// Position angle eastward from the northern point of the apparent disk, in [0°, 360°).
        /// </returns>
        public static Degrees CalculatePositionAngle(
            EquatorialCoordinates bodyCoordinates,
            EquatorialCoordinates sunCoordinates)
        {
            ValidateEquatorialCoordinates(bodyCoordinates, nameof(bodyCoordinates));
            ValidateEquatorialCoordinates(sunCoordinates, nameof(sunCoordinates));

            double bodyRightAscensionRadians = bodyCoordinates.α.ToDecimalDegrees() * DegreesToRadians;
            double bodyDeclinationRadians = bodyCoordinates.δ.ToDecimalDegrees() * DegreesToRadians;
            double sunRightAscensionRadians = sunCoordinates.α.ToDecimalDegrees() * DegreesToRadians;
            double sunDeclinationRadians = sunCoordinates.δ.ToDecimalDegrees() * DegreesToRadians;

            double rightAscensionDifference = sunRightAscensionRadians - bodyRightAscensionRadians;
            double numerator = Math.Cos(sunDeclinationRadians) * Math.Sin(rightAscensionDifference);
            double denominator =
                Math.Sin(sunDeclinationRadians) * Math.Cos(bodyDeclinationRadians)
                - Math.Cos(sunDeclinationRadians) * Math.Sin(bodyDeclinationRadians) * Math.Cos(rightAscensionDifference);

            if (Math.Abs(numerator) < DegeneracyEpsilon && Math.Abs(denominator) < DegeneracyEpsilon)
            {
                double declinationDifferenceDegrees =
                    sunCoordinates.δ.ToDecimalDegrees() - bodyCoordinates.δ.ToDecimalDegrees();
                double raDiffDegrees = NormalizeSignedDegrees(
                    sunCoordinates.α.ToDecimalDegrees() - bodyCoordinates.α.ToDecimalDegrees());

                if (Math.Abs(declinationDifferenceDegrees) < DegeneracyEpsilon
                    && Math.Abs(Math.Abs(raDiffDegrees) - 180.0) < DegeneracyEpsilon)
                {
                    return new Degrees(180.0);
                }

                if (Math.Abs(declinationDifferenceDegrees) < DegeneracyEpsilon
                    && Math.Abs(raDiffDegrees) < DegeneracyEpsilon)
                {
                    return new Degrees(0.0);
                }
            }

            double positionAngleRadians = Math.Atan2(numerator, denominator);
            double positionAngleDegrees = NormalizeUnsignedDegrees(positionAngleRadians * RadiansToDegrees);
            return new Degrees(positionAngleDegrees);
        }

        /// <summary>
        /// Calculates the equatorial bright-limb position angle at a given moment.
        /// </summary>
        /// <remarks>
        /// Supply <paramref name="bodyCoordinates"/> in the same reference frame and epoch
        /// as the solar position returned by <c>new Sun(moment).GetGeocentricPosition()</c>.
        /// </remarks>
        /// <param name="moment">Observation epoch.</param>
        /// <param name="bodyCoordinates">Apparent equatorial coordinates of the Moon or planet.</param>
        /// <returns>Position angle eastward from celestial north in [0°, 360°).</returns>
        public static Degrees CalculatePositionAngle(
            Moment moment,
            EquatorialCoordinates bodyCoordinates)
        {
            ValidateEquatorialCoordinates(bodyCoordinates, nameof(bodyCoordinates));
            EquatorialCoordinates sunCoordinates = new Sun(moment).GetGeocentricPosition();
            return CalculatePositionAngle(bodyCoordinates, sunCoordinates);
        }

        /// <summary>
        /// Expresses an equatorial bright-limb position angle relative to the local zenith.
        /// The result is normalized to [0°, 360°), measured eastward from the zenith point of the disk.
        /// </summary>
        /// <remarks>
        /// Uses horizontal coordinates with altitude <c>h</c> in <c>[-90°, +90°]</c> and azimuth <c>A</c>
        /// measured clockwise (eastward) from north in <c>[0°, 360°)</c>. Subtracts the parallactic angle
        /// (angle at the body from celestial north to zenith, measured eastward) from the equatorial position angle.
        /// </remarks>
        /// <param name="brightLimbPositionAngle">Bright-limb position angle measured eastward from celestial north.</param>
        /// <param name="bodyHorizontal">Horizontal coordinates of the body.</param>
        /// <param name="latitude">Observer's geodetic latitude in degrees, positive north.</param>
        /// <returns>Bright-limb position angle relative to the local zenith, in [0°, 360°).</returns>
        public static Degrees CalculatePositionAngleFromZenith(
            Degrees brightLimbPositionAngle,
            HorizontalCoordinates bodyHorizontal,
            Degrees latitude)
        {
            ValidateFiniteAngle(brightLimbPositionAngle, nameof(brightLimbPositionAngle));
            (double altitudeDegrees, double azimuthDegrees) =
                ValidateHorizontalCoordinates(bodyHorizontal, nameof(bodyHorizontal));
            double latitudeDegrees = ValidateLatitude(latitude, nameof(latitude));

            double h = altitudeDegrees * DegreesToRadians;
            double a = azimuthDegrees * DegreesToRadians;
            double phi = latitudeDegrees * DegreesToRadians;

            double sinDeclination = Math.Sin(phi) * Math.Sin(h) - Math.Cos(phi) * Math.Cos(h) * Math.Cos(a);
            double cosDeclinationSinHourAngle = -Math.Cos(h) * Math.Sin(a);
            double cosDeclinationCosHourAngle = Math.Sin(h) * Math.Cos(phi) - Math.Cos(h) * Math.Sin(phi) * Math.Cos(a);

            double cosDeclination = Math.Sqrt(
                cosDeclinationSinHourAngle * cosDeclinationSinHourAngle
                + cosDeclinationCosHourAngle * cosDeclinationCosHourAngle);

            double parallacticAngleDegrees;
            if (cosDeclination > DegeneracyEpsilon)
            {
                double sinHourAngle = cosDeclinationSinHourAngle / cosDeclination;
                double cosHourAngle = cosDeclinationCosHourAngle / cosDeclination;

                double zenithNumerator = Math.Cos(phi) * sinHourAngle;
                double zenithDenominator =
                    Math.Sin(phi) * cosDeclination
                    - Math.Cos(phi) * sinDeclination * cosHourAngle;

                parallacticAngleDegrees = NormalizeUnsignedDegrees(
                    Math.Atan2(zenithNumerator, zenithDenominator) * RadiansToDegrees);
            }
            else
            {
                parallacticAngleDegrees = 0.0;
            }

            double equatorialAngleDegrees = NormalizeUnsignedDegrees(brightLimbPositionAngle);
            double zenithRelativeAngle = NormalizeUnsignedDegrees(equatorialAngleDegrees - parallacticAngleDegrees);
            return new Degrees(zenithRelativeAngle);
        }

        private static void ValidateEquatorialCoordinates(
            EquatorialCoordinates coordinates,
            string parameterName)
        {
            double declination = coordinates.δ.ToDecimalDegrees();
            double rightAscension = coordinates.α.ToDecimalDegrees();

            if (!double.IsFinite(declination)
                || declination < -90.0
                || declination > 90.0
                || !double.IsFinite(rightAscension))
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    "Equatorial coordinates must contain a finite right ascension and declination in the range [-90, 90] degrees.");
            }
        }

        private static (double AltitudeDegrees, double AzimuthDegrees) ValidateHorizontalCoordinates(
            HorizontalCoordinates coordinates,
            string parameterName)
        {
            double altitude = coordinates.h;
            double azimuth = coordinates.A;

            if (!double.IsFinite(altitude) || altitude < -90.0 || altitude > 90.0)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    "Body altitude must be finite and between -90 and 90 degrees.");
            }

            if (!double.IsFinite(azimuth) || azimuth < 0.0 || azimuth >= 360.0)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    "Body azimuth must be finite and in the range [0, 360) degrees.");
            }

            return (altitude, azimuth);
        }

        private static double ValidateLatitude(Degrees latitude, string parameterName)
        {
            double latitudeValue = ValidateFiniteAngle(latitude, parameterName);
            if (latitudeValue < -90.0 || latitudeValue > 90.0)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    "Latitude must be finite and between -90 and 90 degrees.");
            }

            return latitudeValue;
        }

        private static double ValidateFiniteAngle(Degrees angle, string parameterName)
        {
            double value = angle;
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(parameterName, "Angle must be finite.");
            }

            return value;
        }

        private static double NormalizeUnsignedDegrees(double angleDegrees) =>
            ((angleDegrees % 360.0) + 360.0) % 360.0;

        private static double NormalizeSignedDegrees(double angleDegrees)
        {
            double normalized = NormalizeUnsignedDegrees(angleDegrees);
            return normalized >= 180.0 ? normalized - 360.0 : normalized;
        }
    }
}