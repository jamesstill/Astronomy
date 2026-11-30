using System;
using SquareWidget.Astronomy.Core.CelestialObjects.Stars;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Calculators
{
    /// <summary>
    /// Calculates the position angle of the midpoint of the illuminated limb of the Moon or a planet.
    /// Angles are measured eastward from celestial north in the range [0 degrees, 360 degrees).
    /// </summary>
    public static class BrightLimbCalculator
    {
        /// <summary>
        /// Calculates the equatorial bright-limb position angle using the Meeus equatorial formulation.
        /// </summary>
        /// <param name="bodyCoordinates">Apparent equatorial coordinates of the Moon or planet.</param>
        /// <param name="sunCoordinates">Apparent equatorial coordinates of the Sun.</param>
        /// <returns>
        /// Position angle eastward from the northern point of the apparent disk, in [0 degrees, 360 degrees).
        /// </returns>
        public static Degrees CalculatePositionAngle(
            EquatorialCoordinates bodyCoordinates,
            EquatorialCoordinates sunCoordinates)
        {
            ValidateEquatorialCoordinates(bodyCoordinates, nameof(bodyCoordinates));
            ValidateEquatorialCoordinates(sunCoordinates, nameof(sunCoordinates));

            double bodyRightAscension = bodyCoordinates.α.ToDegrees().ToRadians();
            double bodyDeclination = bodyCoordinates.δ.ToRadians();
            double sunRightAscension = sunCoordinates.α.ToDegrees().ToRadians();
            double sunDeclination = sunCoordinates.δ.ToRadians();

            double rightAscensionDifference = sunRightAscension - bodyRightAscension;
            double numerator = Math.Cos(sunDeclination) * Math.Sin(rightAscensionDifference);
            double denominator =
                Math.Sin(sunDeclination) * Math.Cos(bodyDeclination)
                - Math.Cos(sunDeclination) * Math.Sin(bodyDeclination) * Math.Cos(rightAscensionDifference);

            if (Math.Abs(numerator) < 1e-12 && Math.Abs(denominator) < 1e-12)
            {
                double declinationDifference = sunCoordinates.δ.ToDecimalDegrees() - bodyCoordinates.δ.ToDecimalDegrees();
                double rightAscensionDifferenceDegrees =
                    sunCoordinates.α.ToDegrees().ToReducedAngle() - bodyCoordinates.α.ToDegrees().ToReducedAngle();

                if (rightAscensionDifferenceDegrees > 180.0)
                {
                    rightAscensionDifferenceDegrees -= 360.0;
                }
                else if (rightAscensionDifferenceDegrees < -180.0)
                {
                    rightAscensionDifferenceDegrees += 360.0;
                }

                if (Math.Abs(declinationDifference) < 1e-12
                    && Math.Abs(Math.Abs(rightAscensionDifferenceDegrees) - 180.0) < 1e-12)
                {
                    return new Degrees(180.0);
                }

                if (Math.Abs(declinationDifference) < 1e-12
                    && Math.Abs(rightAscensionDifferenceDegrees) < 1e-12)
                {
                    return new Degrees(0.0);
                }
            }

            double positionAngleRadians = Math.Atan2(numerator, denominator);
            return new Radians(positionAngleRadians).ToDegrees().ToReducedAngle();
        }

        /// <summary>
        /// Calculates the equatorial bright-limb position angle at a given moment.
        /// The Sun coordinates are computed for the same epoch as the supplied body coordinates.
        /// </summary>
        /// <param name="moment">Observation epoch.</param>
        /// <param name="bodyCoordinates">Apparent equatorial coordinates of the Moon or planet.</param>
        /// <returns>Position angle eastward from celestial north in [0 degrees, 360 degrees).</returns>
        public static Degrees CalculatePositionAngle(
            Moment moment,
            EquatorialCoordinates bodyCoordinates)
        {
            EquatorialCoordinates sunCoordinates = new Sun(moment).GetGeocentricPosition();
            return CalculatePositionAngle(bodyCoordinates, sunCoordinates);
        }

        /// <summary>
        /// Expresses an equatorial bright-limb position angle relative to the local zenith.
        /// The result is normalized to [0 degrees, 360 degrees), measured eastward from zenith.
        /// </summary>
        /// <param name="brightLimbPositionAngle">Bright-limb position angle measured from celestial north.</param>
        /// <param name="bodyHorizontal">Horizontal coordinates of the body.</param>
        /// <param name="latitude">Observer's geodetic latitude, positive north.</param>
        /// <returns>Bright-limb position angle relative to the local zenith.</returns>
        public static Degrees CalculatePositionAngleFromZenith(
            Degrees brightLimbPositionAngle,
            HorizontalCoordinates bodyHorizontal,
            Degrees latitude)
        {
            ValidateFiniteAngle(brightLimbPositionAngle, nameof(brightLimbPositionAngle));
            ValidateFiniteAngle(latitude, nameof(latitude));

            double altitude = bodyHorizontal.h;
            double azimuth = bodyHorizontal.A;
            double latitudeValue = latitude;

            if (!double.IsFinite(altitude) || altitude < -90.0 || altitude > 90.0)
            {
                throw new ArgumentOutOfRangeException(nameof(bodyHorizontal), "Body altitude must be finite and between -90 and 90 degrees.");
            }

            if (!double.IsFinite(azimuth) || azimuth < 0.0 || azimuth >= 360.0)
            {
                throw new ArgumentOutOfRangeException(nameof(bodyHorizontal), "Body azimuth must be finite and in the range [0, 360) degrees.");
            }

            if (!double.IsFinite(latitudeValue) || latitudeValue < -90.0 || latitudeValue > 90.0)
            {
                throw new ArgumentOutOfRangeException(nameof(latitude), "Latitude must be finite and between -90 and 90 degrees.");
            }

            double h = altitude * Math.PI / 180.0;
            double a = azimuth * Math.PI / 180.0;
            double phi = latitudeValue * Math.PI / 180.0;

            double sinDeclination = Math.Sin(phi) * Math.Sin(h) - Math.Cos(phi) * Math.Cos(h) * Math.Cos(a);
            double cosDeclinationSinHourAngle = -Math.Cos(h) * Math.Sin(a);
            double cosDeclinationCosHourAngle = Math.Sin(h) * Math.Cos(phi) - Math.Cos(h) * Math.Sin(phi) * Math.Cos(a);

            double cosDeclination = Math.Max(0.0, Math.Sqrt(
                cosDeclinationSinHourAngle * cosDeclinationSinHourAngle
                + cosDeclinationCosHourAngle * cosDeclinationCosHourAngle));

            double zenithNumerator;
            double zenithDenominator;

            if (cosDeclination > 1e-12)
            {
                double sinHourAngle = cosDeclinationSinHourAngle / cosDeclination;
                double cosHourAngle = cosDeclinationCosHourAngle / cosDeclination;

                zenithNumerator = Math.Cos(phi) * sinHourAngle;
                zenithDenominator =
                    Math.Sin(phi) * cosDeclination
                    - Math.Cos(phi) * sinDeclination * cosHourAngle;
            }
            else
            {
                zenithNumerator = 0.0;
                zenithDenominator = 1.0;
            }

            double zenithPositionAngleRadians = Math.Atan2(zenithNumerator, zenithDenominator);
            double zenithPositionAngle = new Radians(zenithPositionAngleRadians).ToDegrees().ToReducedAngle();
            double result = ((double)brightLimbPositionAngle - zenithPositionAngle + 360.0) % 360.0;

            return new Degrees(result);
        }

        private static void ValidateEquatorialCoordinates(
            EquatorialCoordinates coordinates,
            string parameterName)
        {
            double declination = coordinates.δ;
            double rightAscension = coordinates.α.ToDegrees();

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

        private static void ValidateFiniteAngle(Degrees angle, string parameterName)
        {
            double value = angle;
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(parameterName, "Angle must be finite.");
            }
        }
    }
}
