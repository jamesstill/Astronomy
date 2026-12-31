using System;
using SquareWidget.Astronomy.Core.CelestialObjects.Planets;

namespace SquareWidget.Astronomy.Core.UnitsOfMeasure
{
    /// <summary>
    /// Transforms geocentric equatorial coordinates to topocentric coordinates using horizontal parallax.
    /// </summary>
    public static class TopocentricParallax
    {
        /// <summary>
        /// Convert geocentric equatorial coordinates to topocentric equatorial coordinates.
        /// Horizontal parallax specifies the object's distance; observer longitude is east-positive.
        /// Uses Greenwich mean sidereal time for mean coordinates.
        /// </summary>
        public static EquatorialCoordinates ToTopocentric(
            EquatorialCoordinates geocentric,
            Moment moment,
            Degrees latitude,
            Degrees longitude,
            double elevationMeters,
            Degrees horizontalParallax) =>
            ToTopocentric(geocentric, moment, latitude, longitude, elevationMeters, horizontalParallax, false);

        /// <summary>
        /// Convert apparent geocentric equatorial coordinates to topocentric coordinates
        /// using Greenwich apparent sidereal time. Observer longitude is east-positive.
        /// </summary>
        public static EquatorialCoordinates ToTopocentricApparent(
            EquatorialCoordinates geocentric,
            Moment moment,
            Degrees latitude,
            Degrees longitude,
            double elevationMeters,
            Degrees horizontalParallax) =>
            ToTopocentric(geocentric, moment, latitude, longitude, elevationMeters, horizontalParallax, true);

        private static EquatorialCoordinates ToTopocentric(
            EquatorialCoordinates geocentric,
            Moment moment,
            Degrees latitude,
            Degrees longitude,
            double elevationMeters,
            Degrees horizontalParallax,
            bool apparent)
        {
            double latitudeDegrees = latitude;
            double longitudeDegrees = longitude;
            double parallaxDegrees = horizontalParallax;
            double declinationDegrees = geocentric.δ;
            double rightAscensionDegrees = geocentric.α.ToDecimalDegrees();

            ValidateFinite(latitudeDegrees, nameof(latitude));
            ValidateFinite(longitudeDegrees, nameof(longitude));
            ValidateFinite(elevationMeters, nameof(elevationMeters));
            ValidateFinite(parallaxDegrees, nameof(horizontalParallax));
            ValidateFinite(declinationDegrees, nameof(geocentric));
            ValidateFinite(rightAscensionDegrees, nameof(geocentric));
            ValidateMoment(moment);

            if (latitudeDegrees < -90.0 || latitudeDegrees > 90.0)
            {
                throw new ArgumentOutOfRangeException(nameof(latitude), "Latitude must be between -90 and 90 degrees.");
            }

            if (longitudeDegrees < -180.0 || longitudeDegrees > 180.0)
            {
                throw new ArgumentOutOfRangeException(nameof(longitude), "Longitude must be between -180 and 180 degrees.");
            }

            if (elevationMeters <= -Earth.EquatorialRadiusMeters)
            {
                throw new ArgumentOutOfRangeException(nameof(elevationMeters), "Elevation must be greater than the negative Earth equatorial radius.");
            }

            if (parallaxDegrees < 0.0 || parallaxDegrees >= 90.0)
            {
                throw new ArgumentOutOfRangeException(nameof(horizontalParallax), "Horizontal parallax must be between 0 inclusive and 90 exclusive degrees.");
            }

            if (declinationDegrees < -90.0 || declinationDegrees > 90.0)
            {
                throw new ArgumentOutOfRangeException(nameof(geocentric), "Declination must be between -90 and 90 degrees.");
            }

            if (parallaxDegrees == 0.0)
            {
                return geocentric;
            }

            double phi = latitudeDegrees * (Math.PI / 180.0);

            double delta = declinationDegrees * (Math.PI / 180.0);

            double alpha = rightAscensionDegrees * (Math.PI / 180.0);

            double parallax = parallaxDegrees * (Math.PI / 180.0);

            double earthPolarToEquatorialRadiusRatio = 1.0 - Earth.Flattening;
            double u = Math.Atan(earthPolarToEquatorialRadiusRatio * Math.Tan(phi));

            double heightRatio = elevationMeters / Earth.EquatorialRadiusMeters;

            double rhoSinPhi = earthPolarToEquatorialRadiusRatio * Math.Sin(u) + heightRatio * Math.Sin(phi);
            double rhoCosPhi = Math.Cos(u) + heightRatio * Math.Cos(phi);

            SiderealTime siderealTime = new(moment);
            double localSiderealTime = (double)(apparent ? siderealTime.GreenwichApparent : siderealTime.GreenwichMean)
                * (Math.PI / 180.0) + longitudeDegrees * (Math.PI / 180.0);

            double hourAngle = localSiderealTime - alpha;

            double deltaAlpha = Math.Atan2(
                -rhoCosPhi * Math.Sin(parallax) * Math.Sin(hourAngle),
                Math.Cos(delta) - rhoCosPhi * Math.Sin(parallax) * Math.Cos(hourAngle));

            double topocentricRightAscension = alpha + deltaAlpha;

            double topocentricDeclination = Math.Atan2(
                (Math.Sin(delta) - rhoSinPhi * Math.Sin(parallax)) * Math.Cos(deltaAlpha),
                Math.Cos(delta) - rhoCosPhi * Math.Sin(parallax) * Math.Cos(hourAngle));

            RightAscension rightAscension = new(new Radians(topocentricRightAscension).ToDegrees().ToReducedAngle());
            SexagesimalAngle declination = new(new Radians(topocentricDeclination).ToDegrees());
            return new EquatorialCoordinates(declination, rightAscension, geocentric.ε.ToDegrees());
        }

        private static void ValidateMoment(Moment moment)
        {
            if (moment.Month < 1 || moment.Month > 12 || moment.Day < 1
                || moment.Hour < 0 || moment.Hour > 23
                || moment.Minute < 0 || moment.Minute > 59
                || moment.Second < 0 || moment.Second > 59
                || moment.Millisecond < 0 || moment.Millisecond > 999)
            {
                throw new ArgumentOutOfRangeException(nameof(moment), "Moment must contain valid calendar and time components.");
            }

            bool isLeapYear = moment.Year % 4 == 0 && (moment.Year % 100 != 0 || moment.Year % 400 == 0);
            int daysInMonth = moment.Month switch
            {
                2 => isLeapYear ? 29 : 28,
                4 or 6 or 9 or 11 => 30,
                _ => 31
            };

            if (moment.Day > daysInMonth)
            {
                throw new ArgumentOutOfRangeException(nameof(moment), "Moment must contain a valid day for its month.");
            }
        }

        private static void ValidateFinite(double value, string parameterName)
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(parameterName, "Value must be finite.");
            }
        }
    }
}
