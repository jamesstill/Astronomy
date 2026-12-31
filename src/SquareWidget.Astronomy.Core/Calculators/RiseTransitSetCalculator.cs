using System;
using System.Collections.Generic;
using SquareWidget.Astronomy.Core;
using SquareWidget.Astronomy.Core.CelestialObjects;
using SquareWidget.Astronomy.Core.CelestialObjects.Moons;
using SquareWidget.Astronomy.Core.CelestialObjects.Planets;
using SquareWidget.Astronomy.Core.CelestialObjects.Stars;
using SquareWidget.Astronomy.Core.Models;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Calculators
{
    public static class RiseTransitSetCalculator
    {
        private const double SamplingSeconds = 600.0;
        private const double IterationToleranceSeconds = 1.0;
        private const int MaxIterations = 40; // solver guard for bisection

        /// <summary>
        /// Calculates the first rise, transit, and set times for a celestial body within a specified interval from the 
        /// observer's location and the horizon altitude. Source: Meeus (1998), Chapter 15, "Rise, Set, and Transit Times".
        /// </summary>
        /// <param name="body">The celestial body.</param>
        /// <param name="start">The start of the calculation interval.</param>
        /// <param name="end">The end of the calculation interval.</param>
        /// <param name="latitude">The observer's latitude.</param>
        /// <param name="longitude">The observer's longitude in degrees, positive east of Greenwich.</param>
        /// <param name="horizonAltitude">The altitude of the horizon, or <see langword="null"/> to use the default horizon altitude.</param>
        /// <returns>The rise, transit, and set times within the specified interval.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="end"/> is not later than <paramref name="start"/>.</exception>
        public static RiseTransitSetTimes Calculate(
            CelestialBody body,
            Moment start,
            Moment end,
            Degrees latitude,
            Degrees longitude,
            Degrees? horizonAltitude = null) =>
            CalculateWithStatus(body, start, end, latitude, longitude, horizonAltitude).Times;

        /// <summary>
        /// Calculates the first rise, transit, and set times and classifies horizon behavior within
        /// the requested half-open UTC interval. A no-crossing state describes only this interval.
        /// </summary>
        public static RiseTransitSetResult CalculateWithStatus(
            CelestialBody body,
            Moment start,
            Moment end,
            Degrees latitude,
            Degrees longitude,
            Degrees? horizonAltitude = null)
        {
            ValidateInputs(body, start, end, latitude, longitude, horizonAltitude);

            double latitudeDegrees = latitude;
            double longitudeDegrees = longitude;
            ValidateLatitude(latitudeDegrees);
            ValidateLongitude(longitudeDegrees);

            return CalculateCore(
                start,
                end,
                latitudeDegrees,
                longitudeDegrees,
                moment => ResolveEquatorialCoordinates(body, moment),
                moment => horizonAltitude.HasValue
                    ? horizonAltitude.Value
                    : ResolveDefaultHorizonAltitude(body, moment));
        }

        /// <summary>
        /// Calculates rise, transit, and set times from apparent equatorial observations evaluated
        /// at each candidate UTC moment. A supplied horizontal parallax applies a topocentric
        /// correction using the observer location and elevation. The default horizon is caller-defined;
        /// use 0 degrees for a geometric horizon or about -0.5667 degrees for standard refraction.
        /// </summary>
        /// <param name="observeAt">Returns geocentric apparent coordinates and optional horizontal parallax at the requested moment.</param>
        /// <param name="defaultHorizonAltitude">Horizon altitude used unless <paramref name="horizonAltitude"/> overrides it.</param>
        /// <param name="start">Inclusive start of the UTC calculation interval.</param>
        /// <param name="end">Exclusive end of the UTC calculation interval.</param>
        /// <param name="latitude">Observer geodetic latitude, north positive.</param>
        /// <param name="longitude">Observer longitude, east positive.</param>
        /// <param name="horizonAltitude">Optional horizon altitude override, including refraction or semidiameter adjustments.</param>
        /// <param name="elevationMeters">Observer elevation above sea level, used for topocentric parallax.</param>
        public static RiseTransitSetTimes Calculate(
            Func<Moment, BodyObservation> observeAt,
            Degrees defaultHorizonAltitude,
            Moment start,
            Moment end,
            Degrees latitude,
            Degrees longitude,
            Degrees? horizonAltitude = null,
            double elevationMeters = 0.0) =>
            CalculateWithStatus(
                observeAt, defaultHorizonAltitude, start, end, latitude, longitude, horizonAltitude, elevationMeters).Times;

        /// <summary>
        /// Calculates events and horizon-crossing state from caller-provided observations evaluated
        /// at candidate moments within the requested half-open UTC interval.
        /// </summary>
        public static RiseTransitSetResult CalculateWithStatus(
            Func<Moment, BodyObservation> observeAt,
            Degrees defaultHorizonAltitude,
            Moment start,
            Moment end,
            Degrees latitude,
            Degrees longitude,
            Degrees? horizonAltitude = null,
            double elevationMeters = 0.0)
        {
            ValidateObservationInputs(
                observeAt, defaultHorizonAltitude, start, end, latitude, longitude, horizonAltitude, elevationMeters);

            double latitudeDegrees = latitude;
            double longitudeDegrees = longitude;
            Degrees selectedHorizon = horizonAltitude ?? defaultHorizonAltitude;

            return CalculateCore(
                start,
                end,
                latitudeDegrees,
                longitudeDegrees,
                moment =>
                {
                    BodyObservation observation = observeAt(moment);
                    EquatorialCoordinates coordinates = observation.EquatorialCoordinates;
                    ValidateCoordinates(coordinates);

                    return observation.HorizontalParallax.HasValue
                        ? TopocentricParallax.ToTopocentricApparent(
                            coordinates,
                            moment,
                            latitude,
                            longitude,
                            elevationMeters,
                            observation.HorizontalParallax.Value)
                        : coordinates;
                },
                _ => selectedHorizon);
        }

        /// <summary>
        /// Calculates events over the 24 hours beginning at <paramref name="start"/>.
        /// </summary>
        public static RiseTransitSetTimes Calculate(
            Func<Moment, BodyObservation> observeAt,
            Degrees defaultHorizonAltitude,
            Moment start,
            Degrees latitude,
            Degrees longitude,
            Degrees? horizonAltitude = null,
            double elevationMeters = 0.0) =>
            Calculate(
                observeAt,
                defaultHorizonAltitude,
                start,
                start.AddHours(24),
                latitude,
                longitude,
                horizonAltitude,
                elevationMeters);

        /// <summary>Calculates events and horizon state over the 24 hours beginning at <paramref name="start"/>.</summary>
        public static RiseTransitSetResult CalculateWithStatus(
            Func<Moment, BodyObservation> observeAt,
            Degrees defaultHorizonAltitude,
            Moment start,
            Degrees latitude,
            Degrees longitude,
            Degrees? horizonAltitude = null,
            double elevationMeters = 0.0) =>
            CalculateWithStatus(
                observeAt,
                defaultHorizonAltitude,
                start,
                start.AddHours(24),
                latitude,
                longitude,
                horizonAltitude,
                elevationMeters);

        public static RiseTransitSetTimes Calculate(
            CelestialBody body,
            Moment start,
            Degrees latitude,
            Degrees longitude,
            Degrees? horizonAltitude = null) =>
            Calculate(body, start, start.AddHours(24), latitude, longitude, horizonAltitude);

        /// <summary>Calculates events and horizon state over the 24 hours beginning at <paramref name="start"/>.</summary>
        public static RiseTransitSetResult CalculateWithStatus(
            CelestialBody body,
            Moment start,
            Degrees latitude,
            Degrees longitude,
            Degrees? horizonAltitude = null) =>
            CalculateWithStatus(body, start, start.AddHours(24), latitude, longitude, horizonAltitude);

        private static RiseTransitSetResult CalculateCore(
            Moment start,
            Moment end,
            double latitudeDegrees,
            double longitudeDegrees,
            Func<Moment, EquatorialCoordinates> coordinatesAt,
            Func<Moment, double> horizonAt)
        {
            double startJde = start.JDE;
            double endJde = end.JDE;
            if (endJde <= startJde)
            {
                throw new ArgumentOutOfRangeException(nameof(end), "End must be later than start.");
            }

            double[] sampleJde = CreateSamples(startJde, endJde);
            List<double> riseRoots = new();
            List<double> setRoots = new();
            List<double> transitRoots = new();

            double previousResidual = double.NaN;
            double previousJde = double.NaN;
            double minimumResidual = double.PositiveInfinity;
            double maximumResidual = double.NegativeInfinity;
            double[] signedHourAngles = new double[sampleJde.Length];

            for (int i = 0; i < sampleJde.Length; i++)
            {
                Moment candidate = new(sampleJde[i]);
                EquatorialCoordinates coordinates = coordinatesAt(candidate);
                (double altitude, double hourAngle) = CalculateAltitudeAndHourAngle(
                    candidate, coordinates, latitudeDegrees, longitudeDegrees);
                double horizon = horizonAt(candidate);
                double altitudeResidualAtCandidate = altitude - horizon;
                if (sampleJde[i] < endJde)
                {
                    minimumResidual = Math.Min(minimumResidual, altitudeResidualAtCandidate);
                    maximumResidual = Math.Max(maximumResidual, altitudeResidualAtCandidate);
                }
                signedHourAngles[i] = hourAngle;

                if (i > 0)
                {
                    double altitudeResidual = altitudeResidualAtCandidate;
                    Func<double, double> residual = jde => ResolveAltitudeResidual(
                        coordinatesAt, horizonAt, new Moment(jde), latitudeDegrees, longitudeDegrees);
                    FindAltitudeRoots(previousJde, sampleJde[i], previousResidual, altitudeResidual,
                        residual, riseRoots, setRoots, startJde, endJde);
                }

                previousResidual = altitude - horizon;
                previousJde = sampleJde[i];
            }

            for (int i = 1; i < sampleJde.Length; i++)
            {
                if (Math.Abs(signedHourAngles[i] - signedHourAngles[i - 1]) < 180.0
                    && signedHourAngles[i - 1] * signedHourAngles[i] <= 0.0)
                {
                    double left = sampleJde[i - 1];
                    double right = sampleJde[i];
                    double leftResidual = signedHourAngles[i - 1];
                    double rightResidual = signedHourAngles[i];

                    if (leftResidual == 0.0)
                    {
                        AddIfInWindow(transitRoots, left, startJde, endJde);
                    }
                    else if (rightResidual == 0.0)
                    {
                        AddIfInWindow(transitRoots, right, startJde, endJde);
                    }
                    else if (Math.Sign(leftResidual) != Math.Sign(rightResidual))
                    {
                        double root = Bisect(
                            left,
                            right,
                            jde => ResolveSignedHourAngle(
                                coordinatesAt, new Moment(jde), longitudeDegrees, latitudeDegrees));
                        double residualAtRoot = ResolveSignedHourAngle(
                            coordinatesAt, new Moment(root), longitudeDegrees, latitudeDegrees);

                        if (Math.Abs(residualAtRoot) <= 0.01)
                        {
                            AddIfInWindow(transitRoots, root, startJde, endJde);
                        }
                    }
                }
            }

            Deduplicate(riseRoots);
            Deduplicate(setRoots);
            Deduplicate(transitRoots);

            Moment? rise = FirstInWindow(riseRoots, startJde, endJde);
            Moment? transit = FirstInWindow(transitRoots, startJde, endJde);
            Moment? set = FirstInWindow(setRoots, startJde, endJde);

            HorizonCrossingState state = HorizonCrossingState.Normal;
            if (rise == null && set == null)
            {
                if (minimumResidual >= 0.0)
                {
                    state = HorizonCrossingState.Circumpolar;
                }
                else if (maximumResidual < 0.0)
                {
                    state = HorizonCrossingState.NeverRises;
                }
            }

            return new RiseTransitSetResult(state, rise, transit, set);
        }

        private static void ValidateInputs(
            CelestialBody body,
            Moment start,
            Moment end,
            Degrees latitude,
            Degrees longitude,
            Degrees? horizonAltitude)
        {
            if (body == null)
            {
                throw new ArgumentNullException(nameof(body));
            }

            if (body.Planet is Earth)
            {
                throw new ArgumentException("Earth cannot be a target for an Earth-based observer.", nameof(body));
            }

            ValidateMoment(start, nameof(start));
            ValidateMoment(end, nameof(end));

            double latitudeDegrees = latitude;
            double longitudeDegrees = longitude;
            ValidateFinite(latitudeDegrees, nameof(latitude));
            ValidateFinite(longitudeDegrees, nameof(longitude));

            if (horizonAltitude.HasValue)
            {
                double horizonDegrees = horizonAltitude.Value;
                ValidateFinite(horizonDegrees, nameof(horizonAltitude));
                if (horizonDegrees < -90.0 || horizonDegrees > 90.0)
                {
                    throw new ArgumentOutOfRangeException(nameof(horizonAltitude), "Horizon altitude must be between -90 and 90 degrees.");
                }
            }
        }

        private static void ValidateLatitude(double latitudeDegrees)
        {
            if (latitudeDegrees < -90.0 || latitudeDegrees > 90.0)
            {
                throw new ArgumentOutOfRangeException("latitude", "Latitude must be between -90 and 90 degrees.");
            }
        }

        private static void ValidateLongitude(double longitudeDegrees)
        {
            if (longitudeDegrees < -180.0 || longitudeDegrees > 180.0)
            {
                throw new ArgumentOutOfRangeException("longitude", "Longitude must be between -180 and 180 degrees.");
            }
        }

        private static void ValidateMoment(Moment moment, string parameterName)
        {
            if (moment.Month < 1 || moment.Month > 12
                || moment.Day < 1
                || moment.Hour < 0 || moment.Hour > 23
                || moment.Minute < 0 || moment.Minute > 59
                || moment.Second < 0 || moment.Second > 59
                || moment.Millisecond < 0 || moment.Millisecond > 999)
            {
                throw new ArgumentOutOfRangeException(parameterName, "Moment contains invalid calendar or time components.");
            }

            try
            {
                moment.ToDateTime();
            }
            catch (ArgumentOutOfRangeException)
            {
                throw new ArgumentOutOfRangeException(parameterName, "Moment contains an invalid calendar date.");
            }
        }

        private static void ValidateFinite(double value, string parameterName)
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(parameterName, "Value must be finite.");
            }
        }

        private static double[] CreateSamples(double startJde, double endJde)
        {
            double sampleCount = (endJde - startJde) * Constants.SecondsPerDay / SamplingSeconds;
            if (!double.IsFinite(sampleCount) || sampleCount > int.MaxValue - 1)
            {
                throw new ArgumentOutOfRangeException("end", "The requested window is too large.");
            }

            int count = (int)Math.Ceiling(sampleCount) + 1;

            double[] samples = new double[count];
            double stepJde = SamplingSeconds / Constants.SecondsPerDay;

            for (int i = 0; i < count - 1; i++)
            {
                samples[i] = startJde + i * stepJde;
            }

            samples[count - 1] = endJde;
            return samples;
        }

        private static EquatorialCoordinates ResolveEquatorialCoordinates(CelestialBody body, Moment moment)
        {
            if (body.Sun != null)
            {
                return new Sun(moment.ToTerrestrialTime()).GetGeocentricPosition(moment);
            }

            if (body.Moon != null)
            {
                return new Moon(moment).ApparentEquatorialCoordinates;
            }

            if (body.Planet == null)
            {
                throw new InvalidOperationException("CelestialBody must be sun, moon, or planet.");
            }

            return GeocentricPositionCalculator.Calculate(
                moment.ToDateTime(), body.Planet.GetType().Name, moment.ToTerrestrialTime()).EquatorialCoordinates;
        }

        private static double ResolveDefaultHorizonAltitude(CelestialBody body, Moment moment)
        {
            if (body.Sun != null)
            {
                return -0.8333;
            }

            if (body.Moon != null)
            {
                Moon moon = new(moment);
                return 0.7275 * moon.HorizontalParallax - 0.5667;
            }

            return -0.5667;
        }

        private static void ValidateObservationInputs(
            Func<Moment, BodyObservation> observeAt,
            Degrees defaultHorizonAltitude,
            Moment start,
            Moment end,
            Degrees latitude,
            Degrees longitude,
            Degrees? horizonAltitude,
            double elevationMeters)
        {
            if (observeAt == null)
            {
                throw new ArgumentNullException(nameof(observeAt));
            }

            ValidateMoment(start, nameof(start));
            ValidateMoment(end, nameof(end));

            double defaultHorizonDegrees = defaultHorizonAltitude;
            ValidateHorizonAltitude(defaultHorizonDegrees, nameof(defaultHorizonAltitude));
            if (horizonAltitude.HasValue)
            {
                double overrideDegrees = horizonAltitude.Value;
                ValidateHorizonAltitude(overrideDegrees, nameof(horizonAltitude));
            }

            double latitudeDegrees = latitude;
            double longitudeDegrees = longitude;
            ValidateFinite(latitudeDegrees, nameof(latitude));
            ValidateFinite(longitudeDegrees, nameof(longitude));
            ValidateLatitude(latitudeDegrees);
            ValidateLongitude(longitudeDegrees);

            if (!double.IsFinite(elevationMeters) || elevationMeters <= -Earth.EquatorialRadiusMeters)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(elevationMeters),
                    "Elevation must be finite and greater than the negative Earth equatorial radius.");
            }

            if (end.JDE <= start.JDE)
            {
                throw new ArgumentOutOfRangeException(nameof(end), "End must be later than start.");
            }
        }

        private static void ValidateHorizonAltitude(double horizonDegrees, string parameterName)
        {
            ValidateFinite(horizonDegrees, parameterName);
            if (horizonDegrees < -90.0 || horizonDegrees > 90.0)
            {
                throw new ArgumentOutOfRangeException(parameterName, "Horizon altitude must be between -90 and 90 degrees.");
            }
        }

        private static void ValidateCoordinates(EquatorialCoordinates coordinates)
        {
            double rightAscensionDegrees = coordinates.α.ToDecimalDegrees();
            double declinationDegrees = coordinates.δ;
            if (!double.IsFinite(rightAscensionDegrees)
                || !double.IsFinite(declinationDegrees)
                || declinationDegrees < -90.0
                || declinationDegrees > 90.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(coordinates),
                    "Equatorial coordinates must be finite and declination must be between -90 and 90 degrees.");
            }
        }

        private static (double AltitudeDegrees, double SignedHourAngleDegrees) CalculateAltitudeAndHourAngle(
            Moment moment,
            EquatorialCoordinates coordinates,
            double latitudeDegrees,
            double longitudeDegrees)
        {
            double hourAngle = (double)new SiderealTime(moment).GreenwichApparent
                + longitudeDegrees
                - coordinates.α.ToDecimalDegrees();

            hourAngle = ((hourAngle + 180.0) % 360.0 + 360.0) % 360.0 - 180.0;

            double latitudeRadians = latitudeDegrees * Math.PI / 180.0;
            double declinationRadians = coordinates.δ.ToDecimalDegrees() * Math.PI / 180.0;
            double hourAngleRadians = hourAngle * Math.PI / 180.0;

            double sineAltitude = Math.Sin(latitudeRadians) * Math.Sin(declinationRadians)
                + Math.Cos(latitudeRadians) * Math.Cos(declinationRadians) * Math.Cos(hourAngleRadians);
            sineAltitude = Math.Max(-1.0, Math.Min(1.0, sineAltitude));

            return (Math.Asin(sineAltitude) * 180.0 / Math.PI, hourAngle);
        }

        private static double ResolveAltitudeResidual(
            Func<Moment, EquatorialCoordinates> coordinatesAt,
            Func<Moment, double> horizonAt,
            Moment moment,
            double latitudeDegrees,
            double longitudeDegrees)
        {
            EquatorialCoordinates coordinates = coordinatesAt(moment);
            (double altitude, _) = CalculateAltitudeAndHourAngle(
                moment,
                coordinates,
                latitudeDegrees,
                longitudeDegrees);

            return altitude - horizonAt(moment);
        }

        private static double ResolveSignedHourAngle(
            Func<Moment, EquatorialCoordinates> coordinatesAt,
            Moment moment,
            double longitudeDegrees,
            double latitudeDegrees)
        {
            EquatorialCoordinates coordinates = coordinatesAt(moment);
            (_, double hourAngle) = CalculateAltitudeAndHourAngle(
                moment,
                coordinates,
                latitudeDegrees,
                longitudeDegrees);
            return hourAngle;
        }

        private static void FindAltitudeRoots(
            double left, double right, double leftResidual, double rightResidual,
            Func<double, double> residual, List<double> riseRoots, List<double> setRoots,
            double startJde, double endJde)
        {
            if (leftResidual != 0.0 && rightResidual != 0.0
                && Math.Sign(leftResidual) == Math.Sign(rightResidual))
            {
                double extremum = FindExtremum(left, right, residual, leftResidual < 0);
                double extremumResidual = residual(extremum);
                if (Math.Sign(extremumResidual) != Math.Sign(leftResidual))
                {
                    AddAltitudeRoot(left, extremum, leftResidual, extremumResidual,
                        residual, riseRoots, setRoots, startJde, endJde);
                    AddAltitudeRoot(extremum, right, extremumResidual, rightResidual,
                        residual, riseRoots, setRoots, startJde, endJde);
                }
                return;
            }

            AddAltitudeRoot(left, right, leftResidual, rightResidual,
                residual, riseRoots, setRoots, startJde, endJde);
        }

        private static void AddAltitudeRoot(
            double left, double right, double leftResidual, double rightResidual,
            Func<double, double> residual, List<double> riseRoots, List<double> setRoots,
            double startJde, double endJde)
        {
            if (leftResidual == rightResidual || Math.Sign(leftResidual) == Math.Sign(rightResidual))
                return;

            double root = leftResidual == 0.0 ? left
                : rightResidual == 0.0 ? right
                : Bisect(left, right, residual);
            AddIfInWindow(rightResidual > leftResidual ? riseRoots : setRoots, root, startJde, endJde);
        }

        private static double FindExtremum(double left, double right, Func<double, double> residual, bool maximum)
        {
            const double fraction = 0.6180339887498949;
            double first = right - fraction * (right - left);
            double second = left + fraction * (right - left);
            double firstResidual = residual(first);
            double secondResidual = residual(second);

            for (int i = 0; i < MaxIterations
                && (right - left) * Constants.SecondsPerDay > IterationToleranceSeconds / 100.0; i++)
            {
                if ((firstResidual < secondResidual) == maximum)
                {
                    left = first;
                    first = second;
                    firstResidual = secondResidual;
                    second = left + fraction * (right - left);
                    secondResidual = residual(second);
                }
                else
                {
                    right = second;
                    second = first;
                    secondResidual = firstResidual;
                    first = right - fraction * (right - left);
                    firstResidual = residual(first);
                }
            }

            return left + (right - left) / 2.0;
        }

        private static double Bisect(double left, double right, Func<double, double> residual)
        {
            double leftResidual = residual(left);

            for (int i = 0; i < MaxIterations; i++)
            {
                if ((right - left) * Constants.SecondsPerDay <= IterationToleranceSeconds)
                {
                    break;
                }

                double midpoint = left + (right - left) / 2.0;
                double midpointResidual = residual(midpoint);

                if (midpointResidual == 0.0)
                {
                    left = midpoint;
                    right = midpoint;
                    break;
                }

                if (Math.Sign(leftResidual) == Math.Sign(midpointResidual))
                {
                    left = midpoint;
                    leftResidual = midpointResidual;
                }
                else
                {
                    right = midpoint;
                }
            }

            return left + (right - left) / 2.0;
        }

        private static void AddIfInWindow(List<double> roots, double jde, double startJde, double endJde)
        {
            if (jde >= startJde && jde < endJde)
            {
                roots.Add(jde);
            }
        }

        private static void Deduplicate(List<double> roots)
        {
            roots.Sort();

            for (int i = roots.Count - 1; i > 0; i--)
            {
                if ((roots[i] - roots[i - 1]) * Constants.SecondsPerDay <= IterationToleranceSeconds)
                {
                    roots.RemoveAt(i);
                }
            }
        }

        private static Moment? FirstInWindow(List<double> roots, double startJde, double endJde)
        {
            foreach (double jde in roots)
            {
                if (jde >= startJde && jde < endJde)
                {
                    return new Moment(jde);
                }
            }

            return null;
        }
    }
}
