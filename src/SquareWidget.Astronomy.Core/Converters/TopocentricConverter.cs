using ASCOM.Tools;
using SquareWidget.Astronomy.Core.CelestialObjects.Planets;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;
using System;

namespace SquareWidget.Astronomy.Core.Converters
{
    /// <summary>
    /// Converts geocentric physical and apparent geometric quantities into an observer's
    /// topocentric reference frame at a given <see cref="Moment"/> and geodetic location.
    /// </summary>
    /// <remarks>
    /// Builds on topocentric coordinate transformations and oblate-Earth geodetic geometry
    /// (WGS84 flattening and equatorial radius) to adjust apparent positions, range,
    /// angular diameter, and elongation for an observer on or near Earth's surface.
    /// </remarks>
    public static class TopocentricConverter
    {
        private const double DegreesToRadians = Math.PI / 180.0;

        /// <summary>
        /// Converts geocentric equatorial coordinates to topocentric equatorial coordinates
        /// using horizontal parallax for an observer at the specified epoch and location.
        /// </summary>
        /// <param name="geocentricPosition">Geocentric equatorial coordinates of the observed body.</param>
        /// <param name="moment">Epoch at which the topocentric transformation is evaluated.</param>
        /// <param name="latitude">Observer geodetic latitude in degrees (north positive).</param>
        /// <param name="longitude">Observer geodetic longitude in degrees (east positive).</param>
        /// <param name="elevationMeters">Observer elevation above sea level in meters.</param>
        /// <param name="horizontalParallax">Equatorial horizontal parallax of the body in degrees.</param>
        /// <returns>Topocentric equatorial coordinates of the body.</returns>
        public static EquatorialCoordinates ToTopocentricPosition(
            EquatorialCoordinates geocentricPosition,
            Moment moment,
            Degrees latitude,
            Degrees longitude,
            double elevationMeters,
            Degrees horizontalParallax) =>
            TopocentricParallax.ToTopocentric(
                geocentricPosition, moment, latitude, longitude, elevationMeters, horizontalParallax);

        /// <summary>
        /// Computes topocentric distance from geocentric distance and direction, accounting for
        /// the observer's geodetic position, elevation, and Earth's oblateness.
        /// </summary>
        /// <remarks>
        /// Assumes <paramref name="geocentricPosition"/> is expressed in the equatorial reference
        /// frame of <paramref name="moment"/>. Longitude is normalized into <c>[-180°, 180°)</c>
        /// prior to combining with Greenwich sidereal time.
        /// </remarks>
        /// <param name="geocentricDistance">Geocentric distance (<c>Delta_geo</c>) in astronomical units.</param>
        /// <param name="geocentricPosition">Geocentric equatorial position of the observed body.</param>
        /// <param name="moment">Epoch at which topocentric geometry is evaluated.</param>
        /// <param name="latitude">Observer geodetic latitude in degrees (<c>[-90°, +90°]</c>).</param>
        /// <param name="longitude">Observer east-positive geodetic longitude in degrees.</param>
        /// <param name="elevationMeters">Observer elevation above sea level in meters.</param>
        /// <returns>Topocentric distance (<c>Delta_topo</c>) in astronomical units.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="geocentricDistance"/> is not finite or not positive, when
        /// <paramref name="geocentricPosition"/> has non-finite values or declination outside
        /// <c>[-90°, +90°]</c>, when <paramref name="latitude"/> or <paramref name="longitude"/>
        /// is non-finite or latitude is outside <c>[-90°, +90°]</c>, or when
        /// <paramref name="elevationMeters"/> is non-finite or less than or equal to
        /// <c>-Earth.EquatorialRadiusMeters</c>.
        /// </exception>
        public static AstronomicalUnits ToTopocentricDistance(
            AstronomicalUnits geocentricDistance,
            EquatorialCoordinates geocentricPosition,
            Moment moment,
            Degrees latitude,
            Degrees longitude,
            double elevationMeters)
        {
            double distance = geocentricDistance;
            ValidatePositiveFinite(distance, nameof(geocentricDistance));
            ValidateCoordinates(geocentricPosition, nameof(geocentricPosition));

            (double latitudeDegrees, double normalizedLongitudeDegrees) =
                ValidateAndNormalizeObserver(latitude, longitude, elevationMeters);

            double latitudeRadians = latitudeDegrees * DegreesToRadians;
            double siderealRadians =
                ((double)new SiderealTime(moment).GreenwichMean + normalizedLongitudeDegrees) * DegreesToRadians;
            double sinLatitude = Math.Sin(latitudeRadians);
            double cosLatitude = Math.Cos(latitudeRadians);
            double eccentricitySquared = Earth.Flattening * (2.0 - Earth.Flattening);
            double primeVerticalRadius =
                Earth.EquatorialRadiusMeters / Math.Sqrt(1.0 - eccentricitySquared * sinLatitude * sinLatitude);
            double observerRadius = (primeVerticalRadius + elevationMeters) * cosLatitude;
            double observerZ = (primeVerticalRadius * (1.0 - eccentricitySquared) + elevationMeters) * sinLatitude;
            double observerXAu = observerRadius * Math.Cos(siderealRadians) / Constants.AstronomicalUnitMeters;
            double observerYAu = observerRadius * Math.Sin(siderealRadians) / Constants.AstronomicalUnitMeters;
            double observerZAu = observerZ / Constants.AstronomicalUnitMeters;

            double[] geocentricDirection = new double[3];

            Sofa.S2c(
                geocentricPosition.α.ToDegrees().ToRadians(),
                geocentricPosition.δ.ToRadians(),
                geocentricDirection);

            double x = distance * geocentricDirection[0] - observerXAu;
            double y = distance * geocentricDirection[1] - observerYAu;
            double z = distance * geocentricDirection[2] - observerZAu;

            return new AstronomicalUnits(Math.Sqrt(x * x + y * y + z * z));
        }

        /// <summary>
        /// Computes apparent topocentric angular diameter scaled from geocentric angular diameter
        /// (<c>theta_topo = theta_geo * (Delta_geo / Delta_topo)</c>).
        /// </summary>
        /// <param name="geocentricAngularDiameter">Geocentric apparent angular diameter (<c>theta_geo</c>) in degrees.</param>
        /// <param name="geocentricDistance">Geocentric distance (<c>Delta_geo</c>) in astronomical units.</param>
        /// <param name="topocentricDistance">Topocentric distance (<c>Delta_topo</c>) in astronomical units.</param>
        /// <returns>Topocentric apparent angular diameter (<c>theta_topo</c>) in degrees.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="geocentricAngularDiameter"/> is negative or non-finite, or when
        /// <paramref name="geocentricDistance"/> or <paramref name="topocentricDistance"/> is not
        /// finite or not positive.
        /// </exception>
        public static Degrees ToTopocentricAngularDiameter(
            Degrees geocentricAngularDiameter,
            AstronomicalUnits geocentricDistance,
            AstronomicalUnits topocentricDistance)
        {
            double diameter = geocentricAngularDiameter;
            double geocentricRange = geocentricDistance;
            double topocentricRange = topocentricDistance;

            if (!double.IsFinite(diameter) || diameter < 0.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(geocentricAngularDiameter),
                    "Angular diameter must be finite and non-negative.");
            }

            ValidatePositiveFinite(geocentricRange, nameof(geocentricDistance));
            ValidatePositiveFinite(topocentricRange, nameof(topocentricDistance));

            return new Degrees(diameter * (geocentricRange / topocentricRange));
        }

        /// <summary>
        /// Computes the angular separation between two topocentric equatorial positions,
        /// typically an observed body and the Sun.
        /// </summary>
        /// <param name="topocentricBodyPosition">Topocentric equatorial coordinates of the observed body.</param>
        /// <param name="topocentricSunPosition">Topocentric equatorial coordinates of the Sun.</param>
        /// <returns>Topocentric elongation angle in degrees.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="topocentricBodyPosition"/> or <paramref name="topocentricSunPosition"/>
        /// contains non-finite values or declination outside <c>[-90°, +90°]</c>.
        /// </exception>
        public static Degrees ToTopocentricElongation(
            EquatorialCoordinates topocentricBodyPosition,
            EquatorialCoordinates topocentricSunPosition)
        {
            ValidateCoordinates(topocentricBodyPosition, nameof(topocentricBodyPosition));
            ValidateCoordinates(topocentricSunPosition, nameof(topocentricSunPosition));

            double separationRadians = Sofa.Seps(
               topocentricBodyPosition.α.ToDegrees().ToRadians(),
               topocentricBodyPosition.δ.ToRadians(),
               topocentricSunPosition.α.ToDegrees().ToRadians(),
               topocentricSunPosition.δ.ToRadians());

            return new Radians(separationRadians).ToDegrees();
        }

        private static (double LatitudeDegrees, double NormalizedLongitudeDegrees) ValidateAndNormalizeObserver(
            Degrees latitude,
            Degrees longitude,
            double elevationMeters)
        {
            double latitudeDegrees = latitude;
            double longitudeDegrees = longitude;

            if (!double.IsFinite(latitudeDegrees) || latitudeDegrees < -90.0 || latitudeDegrees > 90.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(latitude),
                    "Latitude must be finite and between -90 and 90 degrees.");
            }

            if (!double.IsFinite(longitudeDegrees))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(longitude),
                    "Longitude must be finite.");
            }

            if (!double.IsFinite(elevationMeters) || elevationMeters <= -Earth.EquatorialRadiusMeters)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(elevationMeters),
                    "Elevation must be finite and greater than the negative Earth equatorial radius.");
            }

            double normalizedLongitude = ((longitudeDegrees + 180.0) % 360.0 + 360.0) % 360.0 - 180.0;
            return (latitudeDegrees, normalizedLongitude);
        }

        private static void ValidateCoordinates(EquatorialCoordinates coordinates, string parameterName)
        {
            double rightAscensionDegrees = coordinates.α.ToDecimalDegrees();
            double declinationDegrees = coordinates.δ;

            if (!double.IsFinite(rightAscensionDegrees)
                || !double.IsFinite(declinationDegrees)
                || declinationDegrees < -90.0
                || declinationDegrees > 90.0)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    "Equatorial coordinates must be finite and declination must be between -90 and 90 degrees.");
            }
        }

        private static void ValidatePositiveFinite(double value, string parameterName)
        {
            if (!double.IsFinite(value) || value <= 0.0)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    "Distance must be finite and greater than zero.");
            }
        }
    }
}