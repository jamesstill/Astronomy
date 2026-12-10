using System;
using System.Collections.Generic;
using SquareWidget.Astronomy.Core.Models;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Calculators
{
    /// <summary>
    /// Finds lunar eclipses and their geocentric circumstances using Meeus, Chapter 54.
    /// </summary>
    public static class LunarEclipseCalculator
    {
        public static IReadOnlyList<LunarEclipseCircumstances> Calculate(int year)
        {
            if (year < 1 || year > 9999)
            {
                throw new ArgumentOutOfRangeException(nameof(year), "Year must be between 1 and 9999.");
            }

            Moment start = new(year, 1, 1);
            Moment end = new(year, 12, 31, 23, 59, 59, 999);
            return Calculate(start, end);
        }

        public static IReadOnlyList<LunarEclipseCircumstances> Calculate(Moment start, Moment end)
        {
            double startJde = start.JDE;
            double endJde = end.JDE;
            if (endJde < startJde)
            {
                throw new ArgumentOutOfRangeException(nameof(end), "End moment must be greater than or equal to start moment.");
            }

            int firstLunation = (int)Math.Floor((start.ToDecimalYear() - 2000.0) * 12.3685) - 2;
            int lastLunation = (int)Math.Ceiling((end.ToDecimalYear() - 2000.0) * 12.3685) + 2;
            List<LunarEclipseCircumstances> eclipses = new();

            for (int lunation = firstLunation; lunation <= lastLunation; lunation++)
            {
                LunarEclipseCircumstances? eclipse = CalculateFullMoon(lunation + 0.5);
                if (eclipse is LunarEclipseCircumstances circumstances &&
                    circumstances.MaximumEclipse.JDE >= startJde &&
                    circumstances.MaximumEclipse.JDE <= endJde)
                {
                    eclipses.Add(circumstances);
                }
            }

            return eclipses;
        }

        private static LunarEclipseCircumstances? CalculateFullMoon(double k)
        {
            double t = k / Constants.LunationsPerJulianCentury;
            double t2 = t * t;
            double t3 = t2 * t;
            double t4 = t3 * t;
            double eccentricity = 1.0 - 0.002516 * t - 0.0000074 * t2;
            double sunAnomaly = ToRadians(2.5534 + 29.10535670 * k - 0.0000014 * t2 - 0.00000011 * t3);
            double moonAnomaly = ToRadians(201.5643 + 385.81693528 * k + 0.0107582 * t2 + 0.00001238 * t3 - 0.000000058 * t4);
            double latitudeArgument = ToRadians(160.7108 + 390.67050284 * k - 0.0016118 * t2 - 0.00000227 * t3 + 0.000000011 * t4);
            double node = ToRadians(124.7746 - 1.56375588 * k + 0.0020672 * t2 + 0.00000215 * t3);
            double adjustedLatitude = latitudeArgument - ToRadians(0.02665 * Math.Sin(node));

            double p = 0.2070 * eccentricity * Math.Sin(sunAnomaly)
                + 0.0024 * eccentricity * Math.Sin(2.0 * sunAnomaly)
                - 0.0392 * Math.Sin(moonAnomaly)
                + 0.0116 * Math.Sin(2.0 * moonAnomaly)
                - 0.0073 * eccentricity * Math.Sin(moonAnomaly + sunAnomaly)
                + 0.0067 * eccentricity * Math.Sin(moonAnomaly - sunAnomaly)
                + 0.0118 * Math.Sin(2.0 * adjustedLatitude);

            double q = 5.2207
                - 0.0048 * eccentricity * Math.Cos(sunAnomaly)
                + 0.0020 * eccentricity * Math.Cos(2.0 * sunAnomaly)
                - 0.3299 * Math.Cos(moonAnomaly)
                - 0.0060 * eccentricity * Math.Cos(moonAnomaly + sunAnomaly)
                + 0.0041 * eccentricity * Math.Cos(moonAnomaly - sunAnomaly);

            double w = Math.Abs(Math.Cos(adjustedLatitude));

            double gamma = (p * Math.Cos(adjustedLatitude) + q * Math.Sin(adjustedLatitude)) * (1.0 - 0.0048 * w);

            double u = 0.0059 + 0.0046 * eccentricity * Math.Cos(sunAnomaly)
                - 0.0182 * Math.Cos(moonAnomaly)
                + 0.0004 * Math.Cos(2.0 * moonAnomaly)
                - 0.0005 * Math.Cos(sunAnomaly + moonAnomaly);

            double absoluteGamma = Math.Abs(gamma);
            double penumbralRadius = 1.5573 + u;

            if (absoluteGamma >= penumbralRadius)
            {
                return null;
            }

            double umbralMagnitude = (1.0128 - u - absoluteGamma) / 0.5450;
            double penumbralMagnitude = (penumbralRadius - absoluteGamma) / 0.5450;
            LunarEclipseType type = umbralMagnitude >= 1.0
                ? LunarEclipseType.Total
                : umbralMagnitude > 0.0 ? LunarEclipseType.Partial : LunarEclipseType.Penumbral;

            double a1 = ToRadians(299.77 + 0.107408 * k - 0.009173 * t2);

            double jdeCorrection = -0.4065 * Math.Sin(moonAnomaly)
                + 0.1727 * eccentricity * Math.Sin(sunAnomaly)
                + 0.0161 * Math.Sin(2.0 * moonAnomaly)
                - 0.0097 * Math.Sin(2.0 * adjustedLatitude)
                + 0.0073 * eccentricity * Math.Sin(moonAnomaly - sunAnomaly)
                - 0.0050 * eccentricity * Math.Sin(moonAnomaly + sunAnomaly)
                + 0.0021 * eccentricity * eccentricity * Math.Sin(2.0 * sunAnomaly)
                - 0.0012 * Math.Sin(moonAnomaly - 2.0 * adjustedLatitude)
                - 0.0006 * eccentricity * Math.Sin(moonAnomaly + 2.0 * adjustedLatitude)
                + 0.0005 * eccentricity * Math.Sin(moonAnomaly + 2.0 * sunAnomaly)
                - 0.0004 * Math.Sin(3.0 * moonAnomaly)
                - 0.0003 * eccentricity * Math.Sin(sunAnomaly + 2.0 * adjustedLatitude)
                + 0.0003 * Math.Sin(a1)
                - 0.0002 * eccentricity * Math.Sin(sunAnomaly - 2.0 * adjustedLatitude)
                - 0.0002 * Math.Sin(2.0 * moonAnomaly - sunAnomaly)
                - 0.0002 * Math.Sin(node);

            double meanJde = 2451550.09766 + 29.530588861 * k + 0.00015437 * t2 - 0.000000150 * t3 + 0.00000000073 * t4;
            double maximumJde = meanJde + jdeCorrection;
            Moment maximum = ToUtcMoment(maximumJde);
            double n = 0.5458 + 0.04 * Math.Cos(moonAnomaly);

            Moment? penumbralBegin = GetContact(maximumJde, penumbralRadius, absoluteGamma, n, -1.0);
            Moment? penumbralEnd = GetContact(maximumJde, penumbralRadius, absoluteGamma, n, 1.0);
            Moment? partialBegin = null;
            Moment? partialEnd = null;
            Moment? totalBegin = null;
            Moment? totalEnd = null;

            double umbralRadius = 1.0128 - u;
            if (umbralMagnitude > 0.0)
            {
                partialBegin = GetContact(maximumJde, umbralRadius, absoluteGamma, n, -1.0);
                partialEnd = GetContact(maximumJde, umbralRadius, absoluteGamma, n, 1.0);
            }

            double totalRadius = 0.4679 - u;
            if (type == LunarEclipseType.Total && totalRadius > absoluteGamma)
            {
                totalBegin = GetContact(maximumJde, totalRadius, absoluteGamma, n, -1.0);
                totalEnd = GetContact(maximumJde, totalRadius, absoluteGamma, n, 1.0);
            }

            return new LunarEclipseCircumstances(
                type,
                maximum,
                penumbralBegin,
                penumbralEnd,
                partialBegin,
                partialEnd,
                totalBegin,
                totalEnd,
                penumbralMagnitude,
                umbralMagnitude);
        }

        private static Moment? GetContact(double maximumJde, double shadowRadius, double gamma, double n, double direction)
        {
            if (shadowRadius <= gamma)
            {
                return null;
            }

            double offsetDays = shadowRadius * Math.Sqrt(1.0 - (gamma * gamma) / (shadowRadius * shadowRadius)) / (n * Constants.DaysPerHour);
            return ToUtcMoment(maximumJde + direction * offsetDays);
        }

        private static Moment ToUtcMoment(double jde)
        {
            DateTime terrestrialTime = new Moment(jde).ToDateTime();
            DateTime universalTime = terrestrialTime - DeltaT.GetValue(terrestrialTime.Year);
            return new Moment(universalTime);
        }

        private static double ToRadians(double degrees) => degrees * Math.PI / 180.0;
    }
}
