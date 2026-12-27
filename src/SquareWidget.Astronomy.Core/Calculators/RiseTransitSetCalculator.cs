using System;
using System.Collections.Generic;
using SquareWidget.Astronomy.Core.CelestialObjects;
using SquareWidget.Astronomy.Core.CelestialObjects.Moons;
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
            Degrees? horizonAltitude = null)
        {
            ValidateInputs(body, start, end, latitude, longitude, horizonAltitude);

            double startJde = start.JDE;
            double endJde = end.JDE;
            if (endJde <= startJde)
            {
                throw new ArgumentOutOfRangeException(nameof(end), "End must be later than start.");
            }

            double latitudeDegrees = latitude;
            double longitudeDegrees = longitude;
            ValidateLatitude(latitudeDegrees);
            ValidateLongitude(longitudeDegrees);

            double[] sampleJde = CreateSamples(startJde, endJde);
            List<double> riseRoots = new();
            List<double> setRoots = new();
            List<double> transitRoots = new();

            double previousAltitude = double.NaN;
            double previousHorizon = double.NaN;
            double previousJde = double.NaN;

            double[] signedHourAngles = new double[sampleJde.Length];

            for (int i = 0; i < sampleJde.Length; i++)
            {
                Moment candidate = new(sampleJde[i]);
                EquatorialCoordinates coordinates = ResolveEquatorialCoordinates(body, candidate);
                (double altitude, double hourAngle) = CalculateAltitudeAndHourAngle(
                    candidate,
                    coordinates,
                    latitudeDegrees,
                    longitudeDegrees);

                double horizon = horizonAltitude.HasValue
                    ? horizonAltitude.Value
                    : ResolveDefaultHorizonAltitude(body, candidate);

                signedHourAngles[i] = hourAngle;

                if (i > 0)
                {
                    double altitudeResidual = altitude - horizon;
                    double previousAltitudeResidual = previousAltitude - previousHorizon;

                    if (previousAltitudeResidual == 0.0)
                    {
                        if (altitude > previousAltitude)
                        {
                            AddIfInWindow(riseRoots, previousJde, startJde, endJde);
                        }
                        else
                        {
                            AddIfInWindow(setRoots, previousJde, startJde, endJde);
                        }
                    }
                    else if (altitudeResidual == 0.0)
                    {
                        if (altitude - previousAltitude > 0.0)
                        {
                            AddIfInWindow(riseRoots, sampleJde[i], startJde, endJde);
                        }
                        else
                        {
                            AddIfInWindow(setRoots, sampleJde[i], startJde, endJde);
                        }
                    }
                    else if (Math.Sign(previousAltitudeResidual) != Math.Sign(altitudeResidual))
                    {
                        double root = Bisect(
                            previousJde,
                            sampleJde[i],
                            jde => ResolveAltitudeResidual(
                                body,
                                new Moment(jde),
                                latitudeDegrees,
                                longitudeDegrees,
                                horizonAltitude));

                        double derivative = altitude - previousAltitude;
                        if (derivative > 0.0)
                        {
                            AddIfInWindow(riseRoots, root, startJde, endJde);
                        }
                        else
                        {
                            AddIfInWindow(setRoots, root, startJde, endJde);
                        }
                    }
                }

                previousAltitude = altitude;
                previousHorizon = horizon;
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
                            jde => ResolveSignedHourAngle(body, new Moment(jde), longitudeDegrees, latitudeDegrees));
                        double residualAtRoot = ResolveSignedHourAngle(
                            body,
                            new Moment(root),
                            longitudeDegrees,
                            latitudeDegrees);

                        if (Math.Abs(residualAtRoot) <= 0.01)
                        {
                            AddIfInWindow(transitRoots, root, startJde, endJde);
                        }
                    }
                }
            }

            if (signedHourAngles.Length > 0
                && signedHourAngles[0] == 0.0)
            {
                AddIfInWindow(transitRoots, sampleJde[0], startJde, endJde);
            }

            if (signedHourAngles.Length > 0
                && signedHourAngles[signedHourAngles.Length - 1] == 0.0)
            {
                AddIfInWindow(transitRoots, sampleJde[signedHourAngles.Length - 1], startJde, endJde);
            }

            Deduplicate(riseRoots);
            Deduplicate(setRoots);
            Deduplicate(transitRoots);

            return new RiseTransitSetTimes(
                FirstInWindow(riseRoots, startJde, endJde),
                FirstInWindow(transitRoots, startJde, endJde),
                FirstInWindow(setRoots, startJde, endJde));
        }

        public static RiseTransitSetTimes Calculate(
            CelestialBody body,
            Moment start,
            Degrees latitude,
            Degrees longitude,
            Degrees? horizonAltitude = null) =>
            Calculate(body, start, start.AddHours(24), latitude, longitude, horizonAltitude);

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
                return new Sun(moment).GetGeocentricPosition();
            }

            if (body.Moon != null)
            {
                return new Moon(moment).ApparentEquatorialCoordinates;
            }

            if (body.Planet == null)
            {
                throw new InvalidOperationException("CelestialBody must be sun, moon, or planet.");
            }

            if (body.Planet is SquareWidget.Astronomy.Core.CelestialObjects.Planets.Earth)
            {
                throw new ArgumentException("Rise, transit, and set cannot be calculated for Earth from an Earth-based observer.", nameof(body));
            }

            return GeocentricPositionCalculator.Calculate(moment.ToDateTime(), body.Planet.GetType().Name).EquatorialCoordinates;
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
            CelestialBody body,
            Moment moment,
            double latitudeDegrees,
            double longitudeDegrees,
            Degrees? horizonAltitude)
        {
            EquatorialCoordinates coordinates = ResolveEquatorialCoordinates(body, moment);
            (double altitude, _) = CalculateAltitudeAndHourAngle(
                moment,
                coordinates,
                latitudeDegrees,
                longitudeDegrees);

            double horizon = horizonAltitude.HasValue
                ? horizonAltitude.Value
                : ResolveDefaultHorizonAltitude(body, moment);

            return altitude - horizon;
        }

        private static double ResolveSignedHourAngle(
            CelestialBody body,
            Moment moment,
            double longitudeDegrees,
            double latitudeDegrees)
        {
            EquatorialCoordinates coordinates = ResolveEquatorialCoordinates(body, moment);
            (_, double hourAngle) = CalculateAltitudeAndHourAngle(
                moment,
                coordinates,
                latitudeDegrees,
                longitudeDegrees);
            return hourAngle;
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
