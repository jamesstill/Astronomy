using SquareWidget.Astronomy.Core.Calculators;
using SquareWidget.Astronomy.Core.CelestialObjects;
using SquareWidget.Astronomy.Core.CelestialObjects.Moons;
using SquareWidget.Astronomy.Core.CelestialObjects.Planets;
using SquareWidget.Astronomy.Core.CelestialObjects.Stars;
using SquareWidget.Astronomy.Core.Models;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Tests
{
    public class RiseTransitSetCalculatorTests
    {
        [Fact]
        public void Sun_EquatorAtEquinox_ReturnsExpectedEventOrder()
        {
            Moment start = new(2024, 3, 20, 0, 0);
            CelestialBody body = CelestialBody.FromSun(start);
            Degrees latitude = new(0);
            Degrees longitude = new(0);

            RiseTransitSetTimes times = RiseTransitSetCalculator.Calculate(
                body, start, latitude, longitude);

            Assert.NotNull(times.Rise);
            Assert.NotNull(times.Transit);
            Assert.NotNull(times.Set);

            Assert.True(times.Rise.Value.ToDateTime() < times.Transit.Value.ToDateTime());
            Assert.True(times.Transit.Value.ToDateTime() < times.Set.Value.ToDateTime());
            Assert.InRange(times.Rise.Value.Hour, 5, 7);
            Assert.InRange(times.Transit.Value.Hour, 11, 13);
            Assert.InRange(times.Set.Value.Hour, 17, 19);
        }

        [Theory]
        [InlineData(6, 21, HorizonCrossingState.Circumpolar)]
        [InlineData(12, 21, HorizonCrossingState.NeverRises)]
        public void HighLatitudeSun_ClassifiesNoCrossingsAndRetainsTransit(
            int month, int day, HorizonCrossingState expectedState)
        {
            Moment start = new(2024, month, day, 0, 0);
            CelestialBody body = CelestialBody.FromSun(start);

            RiseTransitSetResult result = RiseTransitSetCalculator.CalculateWithStatus(
                body, start, new Degrees(80), new Degrees(0));

            Assert.Equal(expectedState, result.State);
            Assert.Null(result.Rise);
            Assert.Null(result.Set);
            Assert.NotNull(result.Transit);
            Assert.Equal(new RiseTransitSetTimes(result.Rise, result.Transit, result.Set), result.Times);
        }

        [Fact]
        public void ObservationOverload_ClassifiesNeverRisesAtCustomThreshold()
        {
            Moment start = new(2024, 3, 20, 0, 0);
            EquatorialCoordinates coordinates = new(
                new SexagesimalAngle(20), new RightAscension(0), new Degrees(23.4));

            RiseTransitSetResult result = RiseTransitSetCalculator.CalculateWithStatus(
                _ => new BodyObservation(coordinates),
                new Degrees(89),
                start,
                new Degrees(0),
                new Degrees(0));

            Assert.Equal(HorizonCrossingState.NeverRises, result.State);
            Assert.Null(result.Rise);
            Assert.Null(result.Set);
            Assert.NotNull(result.Transit);
        }

        [Fact]
        public void Moon_RiseAtWindowStartIsIncludedAndAtWindowEndIsExcluded()
        {
            Moment dayStart = new(2024, 1, 15, 0, 0);
            CelestialBody body = CelestialBody.FromMoon(dayStart);
            RiseTransitSetTimes day = RiseTransitSetCalculator.Calculate(
                body, dayStart, new Degrees(51.4778), new Degrees(-0.0005));
            Assert.NotNull(day.Rise);

            Moment rise = day.Rise.Value;
            RiseTransitSetResult startsAtRise = RiseTransitSetCalculator.CalculateWithStatus(
                body, rise, rise.AddHours(10.0 / 60.0), new Degrees(51.4778), new Degrees(-0.0005));
            RiseTransitSetResult endsAtRise = RiseTransitSetCalculator.CalculateWithStatus(
                body, rise.AddHours(-10.0 / 60.0), rise, new Degrees(51.4778), new Degrees(-0.0005));

            Assert.NotNull(startsAtRise.Rise);
            Assert.True(startsAtRise.Rise.Value.JDE >= rise.JDE);
            Assert.Null(endsAtRise.Rise);
        }

        [Fact]
        public void RiseExactlyAtWindowEnd_IsExcludedFromClassification()
        {
            Moment end = new(2024, 3, 20, 6, 0);
            Moment start = end.AddHours(-10.0 / 60.0);
            EquatorialCoordinates coordinates = new(
                new SexagesimalAngle(0), new RightAscension(0), new Degrees(0));
            double hourAngle = ((double)new SiderealTime(end).GreenwichApparent + 180.0) % 360.0;
            hourAngle = (hourAngle + 360.0) % 360.0 - 180.0;
            double horizon = Math.Asin(Math.Cos(hourAngle * Math.PI / 180.0)) * 180.0 / Math.PI;

            RiseTransitSetResult result = RiseTransitSetCalculator.CalculateWithStatus(
                _ => new BodyObservation(coordinates), new Degrees(horizon),
                start, end, new Degrees(0), new Degrees(0));
            RiseTransitSetResult beforeEnd = RiseTransitSetCalculator.CalculateWithStatus(
                _ => new BodyObservation(coordinates), new Degrees(horizon - 0.1),
                start, end, new Degrees(0), new Degrees(0));

            Assert.Equal(HorizonCrossingState.NeverRises, result.State);
            Assert.Null(result.Rise);
            Assert.Null(result.Set);
            Assert.Equal(HorizonCrossingState.Normal, beforeEnd.State);
            Assert.NotNull(beforeEnd.Rise);
            Assert.True(beforeEnd.Rise.Value.JDE < end.JDE);
        }

        [Fact]
        public void Moon_ReturnsAllEventsWithin24HourWindow()
        {
            Moment start = new(2024, 1, 15, 0, 0);
            CelestialBody body = CelestialBody.FromMoon(start);

            RiseTransitSetTimes times = RiseTransitSetCalculator.Calculate(
                body,
                start,
                new Degrees(51.4778),
                new Degrees(-0.0005));

            Assert.NotNull(times.Rise);
            Assert.NotNull(times.Transit);
            Assert.NotNull(times.Set);
            Assert.True(times.Rise.Value.JDE >= start.JDE);
            Assert.True(times.Rise.Value.JDE < start.AddHours(24).JDE);
        }

        [Fact]
        public void Planet_ReturnsEventsForMars()
        {
            Moment start = new(2024, 1, 15, 0, 0);
            CelestialBody body = CelestialBody.FromPlanet(PlanetName.Mars, start);

            RiseTransitSetTimes times = RiseTransitSetCalculator.Calculate(
                body,
                start,
                new Degrees(51.4778),
                new Degrees(-0.0005));

            Assert.True(times.Rise is not null || times.Transit is not null || times.Set is not null);
        }

        [Fact]
        public void Jupiter_CorvallisDecember2026_ReturnsNighttimeEvents()
        {
            Moment start = new(2026, 12, 19, 8, 0);
            CelestialBody body = CelestialBody.FromPlanet(PlanetName.Jupiter, start);

            RiseTransitSetTimes times = RiseTransitSetCalculator.Calculate(
                body,
                start,
                new Degrees(44.5646),
                new Degrees(-123.2620));

            Assert.NotNull(times.Rise);
            Assert.NotNull(times.Transit);
            Assert.NotNull(times.Set);

            TimeZoneInfo pacific = TimeZoneInfo.FindSystemTimeZoneById("Pacific Standard Time");
            DateTime rise = TimeZoneInfo.ConvertTimeFromUtc(times.Rise.Value.ToDateTime(), pacific);
            DateTime transit = TimeZoneInfo.ConvertTimeFromUtc(times.Transit.Value.ToDateTime(), pacific);
            DateTime set = TimeZoneInfo.ConvertTimeFromUtc(times.Set.Value.ToDateTime(), pacific);

            Assert.InRange(rise, new DateTime(2026, 12, 19, 21, 0, 0), new DateTime(2026, 12, 19, 21, 30, 0));
            Assert.InRange(transit, new DateTime(2026, 12, 19, 4, 0, 0), new DateTime(2026, 12, 19, 4, 30, 0));
            Assert.InRange(set, new DateTime(2026, 12, 19, 10, 40, 0), new DateTime(2026, 12, 19, 11, 40, 0));
        }

        [Fact]
        public void HorizonOverride_AtUnreachableAltitudeSuppressesRiseAndSet()
        {
            Moment start = new(2024, 3, 20, 0, 0);
            CelestialBody body = CelestialBody.FromSun(start);

            RiseTransitSetTimes times = RiseTransitSetCalculator.Calculate(
                body,
                start,
                new Degrees(45),
                new Degrees(0),
                new Degrees(89));

            Assert.Null(times.Rise);
            Assert.Null(times.Set);
            Assert.NotNull(times.Transit);
        }

        [Fact]
        public void HorizonOverride_JustBelowMaximum_FindsBothCrossingsBetweenSamples()
        {
            Moment start = new(2024, 3, 20, 12, 0);
            CelestialBody body = CelestialBody.FromSun(start);
            const double latitude = 45;
            double left = start.JDE;
            double right = start.AddHours(0.25).JDE;
            for (int i = 0; i < 40; i++)
            {
                double first = left + (right - left) / 3;
                double second = right - (right - left) / 3;
                if (SolarAltitude(new Moment(first), latitude) < SolarAltitude(new Moment(second), latitude))
                    left = first;
                else
                    right = second;
            }

            Moment peak = new((left + right) / 2);
            double maximum = SolarAltitude(peak, latitude);
            Moment windowStart = peak.AddHours(-2.0 / 60);
            Moment windowEnd = peak.AddHours(2.0 / 60);
            RiseTransitSetTimes grazing = RiseTransitSetCalculator.Calculate(
                body, windowStart, windowEnd, new Degrees(latitude), new Degrees(0), new Degrees(maximum - 0.00001));
            RiseTransitSetTimes above = RiseTransitSetCalculator.Calculate(
                body, windowStart, windowEnd, new Degrees(latitude), new Degrees(0), new Degrees(maximum + 0.00001));

            Assert.NotNull(grazing.Rise);
            Assert.NotNull(grazing.Set);
            Assert.True(grazing.Rise.Value.JDE < peak.JDE);
            Assert.True(grazing.Set.Value.JDE > peak.JDE);
            Assert.Null(above.Rise);
            Assert.Null(above.Set);
        }

        [Theory]
        [InlineData(true, -0.4, 5.0)]
        [InlineData(true, -5.0, 0.4)]
        [InlineData(true, -0.75, 0.75)]
        [InlineData(false, -0.4, 5.0)]
        [InlineData(false, -5.0, 0.4)]
        [InlineData(false, -0.75, 0.75)]
        public void HorizonOverride_FindsGrazingCrossingsNearIntervalBoundaries(
            bool maximum, double startOffsetSeconds, double endOffsetSeconds)
        {
            Moment start = new(2024, 3, 20, maximum ? 12 : 0, 0);
            CelestialBody body = CelestialBody.FromSun(start);
            const double latitude = 45;
            double left = start.JDE;
            double right = start.AddHours(0.25).JDE;
            for (int i = 0; i < 40; i++)
            {
                double first = left + (right - left) / 3;
                double second = right - (right - left) / 3;
                if ((SolarAltitude(new Moment(first), latitude) < SolarAltitude(new Moment(second), latitude)) == maximum)
                    left = first;
                else
                    right = second;
            }

            Moment extremum = new((left + right) / 2);
            Moment windowStart = extremum.AddHours(startOffsetSeconds / 3600);
            Moment windowEnd = extremum.AddHours(endOffsetSeconds / 3600);
            double extremeAltitude = SolarAltitude(extremum, latitude);
            double closestAltitude = SolarAltitude(
                Math.Abs(startOffsetSeconds) < Math.Abs(endOffsetSeconds) ? windowStart : windowEnd, latitude);
            double horizon = (extremeAltitude + closestAltitude) / 2;

            RiseTransitSetTimes times = RiseTransitSetCalculator.Calculate(
                body, windowStart, windowEnd, new Degrees(latitude), new Degrees(0), new Degrees(horizon));

            Assert.NotNull(times.Rise);
            Assert.NotNull(times.Set);
            Assert.InRange(times.Rise.Value.JDE, windowStart.JDE, windowEnd.JDE);
            Assert.InRange(times.Set.Value.JDE, windowStart.JDE, windowEnd.JDE);
            Assert.Equal(maximum, times.Rise.Value.JDE < times.Set.Value.JDE);
        }

        [Theory]
        [InlineData(-20, 20)]
        [InlineData(-20, 580)]
        [InlineData(-580, 20)]
        [InlineData(-20, 1180)]
        [InlineData(-1180, 20)]
        public void Transit_IsDetectedInShortAndBoundaryWindows(int startOffsetSeconds, int endOffsetSeconds)
        {
            Moment start = new(2024, 3, 20, 0, 0);
            CelestialBody body = CelestialBody.FromSun(start);
            Moment transit = RiseTransitSetCalculator.Calculate(body, start, new Degrees(0), new Degrees(0)).Transit!.Value;
            Moment windowStart = transit.AddHours(startOffsetSeconds / 3600.0);
            Moment windowEnd = transit.AddHours(endOffsetSeconds / 3600.0);

            RiseTransitSetTimes times = RiseTransitSetCalculator.Calculate(
                body, windowStart, windowEnd, new Degrees(0), new Degrees(0));

            Assert.NotNull(times.Transit);
            Assert.InRange(Math.Abs((times.Transit.Value.JDE - transit.JDE) * 86400), 0, 1);
        }

        [Fact]
        public void HourAngleWrap_IsNotATransit()
        {
            Moment start = new(2024, 3, 20, 0, 0);
            CelestialBody body = CelestialBody.FromSun(start);
            RiseTransitSetTimes times = RiseTransitSetCalculator.Calculate(
                body, start, start.AddHours(1), new Degrees(0), new Degrees(0));
            Assert.Null(times.Transit);
        }

        [Theory]
        [InlineData(2024, 3, 10, 23, false)]
        [InlineData(2024, 11, 3, 25, true)]
        public void LocalDateWindow_AccountsForPacificDaylightSaving(
            int year, int month, int day, int expectedHours, bool transitInLocalDate)
        {
            TimeZoneInfo pacific = TimeZoneInfo.FindSystemTimeZoneById("Pacific Standard Time");
            DateTime localMidnight = new(year, month, day);
            Moment start = new(TimeZoneInfo.ConvertTimeToUtc(localMidnight, pacific));
            Moment end = new(TimeZoneInfo.ConvertTimeToUtc(localMidnight.AddDays(1), pacific));
            Assert.Equal(expectedHours, (end.ToDateTime() - start.ToDateTime()).TotalHours);

            Moment target = new(new DateTime(year, month, day, 7, 30, 0, DateTimeKind.Utc).AddDays(1));
            EquatorialCoordinates coordinates = new Moon(target).ApparentEquatorialCoordinates;
            double longitude = coordinates.α.ToDecimalDegrees() - (double)new SiderealTime(target).GreenwichApparent;
            longitude = ((longitude + 180) % 360 + 360) % 360 - 180;
            CelestialBody body = CelestialBody.FromMoon(start);

            RiseTransitSetTimes localDate = RiseTransitSetCalculator.Calculate(
                body, start, end, new Degrees(0), new Degrees(longitude));
            RiseTransitSetTimes fixedDay = RiseTransitSetCalculator.Calculate(
                body, start, new Degrees(0), new Degrees(longitude));

            Assert.Equal(transitInLocalDate, localDate.Transit.HasValue);
            Assert.Equal(!transitInLocalDate, fixedDay.Transit.HasValue);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void HistoricalTransit_UsesTerrestrialEphemerisAndApparentSiderealTime(bool planet)
        {
            Moment start = new(1000, 3, 20, 0, 0);
            CelestialBody body = planet
                ? CelestialBody.FromPlanet(PlanetName.Mars, start)
                : CelestialBody.FromSun(start);
            RiseTransitSetTimes times = RiseTransitSetCalculator.Calculate(
                body, start, new Degrees(0), new Degrees(0));
            Assert.NotNull(times.Transit);

            Moment transit = times.Transit.Value;
            Moment tt = transit.ToTerrestrialTime();
            EquatorialCoordinates coordinates = planet
                ? GeocentricPositionCalculator.Calculate(tt.ToDateTime(), PlanetName.Mars).EquatorialCoordinates
                : new Sun(tt).GetGeocentricPosition();
            double hourAngle = (double)new SiderealTime(transit).GreenwichApparent - coordinates.α.ToDecimalDegrees();
            hourAngle = ((hourAngle + 180) % 360 + 360) % 360 - 180;
            Assert.InRange(Math.Abs(hourAngle), 0, 0.0025);
        }

        [Fact]
        public void Moon_UsesUtcForEarthOrientation()
        {
            Moment moment = new(1000, 3, 20, 0, 0);
            Moon moon = new(moment);
            Nutation expected = new Earth(moment).Nutation;
            Assert.Equal(expected.ΔΨ.ToDecimalDegrees(), moon.Nutation.ΔΨ.ToDecimalDegrees());
            Assert.Equal(expected.ε.ToDecimalDegrees(), moon.Nutation.ε.ToDecimalDegrees());
        }

        [Fact]
        public void EarthTargetThrows()
        {
            Moment start = new(2024, 1, 1, 0, 0);
            CelestialBody body = CelestialBody.FromPlanet(PlanetName.Earth, start);
            Assert.Throws<ArgumentException>(() =>
                RiseTransitSetCalculator.Calculate(body, start, new Degrees(0), new Degrees(0)));
        }

        private static double SolarAltitude(Moment utc, double latitude)
        {
            Moment tt = utc.ToTerrestrialTime();
            Sun sun = new(tt);
            double omega = (125.04 - 1934.136 * tt.T) * Math.PI / 180;
            double longitude = ((double)sun.TrueLongitude - 0.00569 - 0.00478 * Math.Sin(omega)) * Math.PI / 180;
            double obliquity = ((double)new Earth(utc).MeanObliquity.ToDegrees()
                + 0.00256 * Math.Cos(omega)) * Math.PI / 180;
            Radians ra = new(Math.Atan2(Math.Cos(obliquity) * Math.Sin(longitude), Math.Cos(longitude)));
            RightAscension rightAscension = new(ra.ToDegrees().ToReducedAngle());
            Radians dec = new(Math.Asin(Math.Sin(obliquity) * Math.Sin(longitude)));
            SexagesimalAngle declinationAngle = new(dec.ToDegrees());
            double hourAngle = ((double)new SiderealTime(utc).GreenwichApparent
                - rightAscension.ToDecimalDegrees()) * Math.PI / 180;
            double declination = declinationAngle.ToDecimalDegrees() * Math.PI / 180;
            double lat = latitude * Math.PI / 180;
            return Math.Asin(Math.Sin(lat) * Math.Sin(declination)
                + Math.Cos(lat) * Math.Cos(declination) * Math.Cos(hourAngle)) * 180 / Math.PI;
        }

        [Fact]
        public void EastWestLongitude_ShiftsTransitByApproximatelyOneHour()
        {
            Moment start = new(2024, 3, 20, 0, 0);
            CelestialBody body = CelestialBody.FromSun(start);

            RiseTransitSetTimes west = RiseTransitSetCalculator.Calculate(
                body, start, new Degrees(0), new Degrees(-15));
            RiseTransitSetTimes east = RiseTransitSetCalculator.Calculate(
                body, start, new Degrees(0), new Degrees(15));

            Assert.NotNull(west.Transit);
            Assert.NotNull(east.Transit);

            double differenceHours = (east.Transit.Value.JDE - west.Transit.Value.JDE) * 24.0;
            Assert.InRange(differenceHours, -2.1, -1.9);
        }

        [Fact]
        public void ExplicitWindow_ReturnsNoEventAtEndBoundary()
        {
            Moment start = new(2024, 3, 20, 0, 0);
            Moment end = new(2024, 3, 20, 6, 0);
            CelestialBody body = CelestialBody.FromSun(start);

            RiseTransitSetTimes beforeRiseEnd = RiseTransitSetCalculator.Calculate(
                body, start, end, new Degrees(0), new Degrees(0));

            Assert.Null(beforeRiseEnd.Rise);
            Assert.True(beforeRiseEnd.Transit is null || beforeRiseEnd.Transit.Value.JDE < end.JDE);
        }

        [Fact]
        public void GregorianReformDate_ReturnsEvents()
        {
            Moment start = new(1582, 10, 10, 0, 0);
            CelestialBody body = CelestialBody.FromSun(start);

            RiseTransitSetTimes times = RiseTransitSetCalculator.Calculate(
                body, start, new Degrees(0), new Degrees(0));

            Assert.NotNull(times.Transit);
            Assert.InRange(times.Transit.Value.JDE, start.JDE, start.AddDays(1).JDE);
        }

        [Fact]
        public void InvalidLatitudeThrows()
        {
            Moment start = new(2024, 1, 1, 0, 0);
            CelestialBody body = CelestialBody.FromSun(start);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                RiseTransitSetCalculator.Calculate(
                    body, start, new Degrees(91), new Degrees(0)));
        }

        [Fact]
        public void InvalidWindowThrows()
        {
            Moment start = new(2024, 1, 2, 0, 0);
            Moment end = new(2024, 1, 1, 0, 0);
            CelestialBody body = CelestialBody.FromSun(start);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                RiseTransitSetCalculator.Calculate(
                    body, start, end, new Degrees(0), new Degrees(0)));
        }

        [Fact]
        public void InvalidHorizonThrows()
        {
            Moment start = new(2024, 1, 1, 0, 0);
            CelestialBody body = CelestialBody.FromSun(start);
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                RiseTransitSetCalculator.Calculate(
                    body, start, new Degrees(0), new Degrees(0), new Degrees(-91)));
        }

        [Fact]
        public void NullBodyThrows()
        {
            Moment start = new(2024, 1, 1, 0, 0);
            Assert.Throws<ArgumentNullException>(() =>
                RiseTransitSetCalculator.Calculate(
                    null!, start, new Degrees(0), new Degrees(0)));
        }

        [Fact]
        public void ObservationOverload_UsesCustomHorizon()
        {
            Moment start = new(2024, 3, 20, 0, 0);
            EquatorialCoordinates coordinates = new(
                new SexagesimalAngle(0.0), new RightAscension(0.0), new Degrees(23.4));
            BodyObservation ObserveAt(Moment moment)
            {
                return new BodyObservation(coordinates);
            }

            RiseTransitSetTimes geometric = RiseTransitSetCalculator.Calculate(
                ObserveAt,
                new Degrees(0),
                start,
                new Degrees(0),
                new Degrees(0));
            RiseTransitSetTimes raisedHorizon = RiseTransitSetCalculator.Calculate(
                ObserveAt,
                new Degrees(0),
                start,
                new Degrees(0),
                new Degrees(0),
                new Degrees(10));

            Assert.NotNull(geometric.Rise);
            Assert.NotNull(geometric.Transit);
            Assert.NotNull(geometric.Set);
            Assert.NotNull(raisedHorizon.Rise);
            Assert.True(Math.Abs((raisedHorizon.Rise.Value.JDE - geometric.Rise.Value.JDE) * 86400) > 60);
        }

        [Fact]
        public void ObservationOverload_RefinesUsingPositionsAtEachMoment()
        {
            Moment start = new(2024, 3, 20, 0, 0);
            Moment expectedTransit = new(2024, 3, 20, 6, 3, 17);
            double targetRightAscension = (double)new SiderealTime(expectedTransit).GreenwichApparent;
            BodyObservation ObserveAt(Moment moment) => new(new EquatorialCoordinates(
                new SexagesimalAngle(0),
                new RightAscension(targetRightAscension + 5.0 * (moment.JDE - expectedTransit.JDE) * 24.0),
                new Degrees(23.4)));

            RiseTransitSetTimes times = RiseTransitSetCalculator.Calculate(
                ObserveAt, new Degrees(0), start, new Degrees(0), new Degrees(0));

            Assert.NotNull(times.Transit);
            Assert.InRange(Math.Abs((times.Transit.Value.JDE - expectedTransit.JDE) * 86400), 0, 1);
        }

        [Fact]
        public void ObservationOverload_AppliesTopocentricParallax()
        {
            Moment start = new(2024, 3, 20, 0, 0);
            double rightAscension = (double)new SiderealTime(start).GreenwichApparent - 30.0;
            EquatorialCoordinates coordinates = new(
                new SexagesimalAngle(20.0), new RightAscension(rightAscension), new Degrees(23.4));

            RiseTransitSetTimes geocentric = RiseTransitSetCalculator.Calculate(
                _ => new BodyObservation(coordinates),
                new Degrees(-0.5667),
                start,
                new Degrees(45),
                new Degrees(0));
            RiseTransitSetTimes topocentric = RiseTransitSetCalculator.Calculate(
                _ => new BodyObservation(coordinates, new Degrees(5)),
                new Degrees(-0.5667),
                start,
                new Degrees(45),
                new Degrees(0),
                elevationMeters: 1000);

            Assert.NotNull(geocentric.Rise);
            Assert.NotNull(topocentric.Rise);
            Assert.True(Math.Abs((topocentric.Rise.Value.JDE - geocentric.Rise.Value.JDE) * 86400) > 10);
        }

        [Fact]
        public void ObservationOverload_UsesApparentSiderealTimeForParallax()
        {
            Moment start = new(2000, 1, 1, 0, 0);
            EquatorialCoordinates coordinates = new(
                new SexagesimalAngle(20), new RightAscension(120), new Degrees(23.4));
            Degrees latitude = new(45);
            Degrees longitude = new(0);
            Degrees parallax = new(30);

            RiseTransitSetTimes actual = RiseTransitSetCalculator.Calculate(
                _ => new BodyObservation(coordinates, parallax),
                new Degrees(0), start, latitude, longitude);
            RiseTransitSetTimes expected = RiseTransitSetCalculator.Calculate(
                moment => new BodyObservation(TopocentricParallax.ToTopocentricApparent(
                    coordinates, moment, latitude, longitude, 0, parallax)),
                new Degrees(0), start, latitude, longitude);
            RiseTransitSetTimes mean = RiseTransitSetCalculator.Calculate(
                moment => new BodyObservation(TopocentricParallax.ToTopocentric(
                    coordinates, moment, latitude, longitude, 0, parallax)),
                new Degrees(0), start, latitude, longitude);

            Assert.NotNull(actual.Rise);
            Assert.NotNull(expected.Rise);
            Assert.NotNull(mean.Rise);
            Assert.Equal(expected.Rise.Value.JDE, actual.Rise.Value.JDE);
            Assert.Equal(expected.Transit?.JDE, actual.Transit?.JDE);
            Assert.Equal(expected.Set?.JDE, actual.Set?.JDE);
            Assert.True(mean.Rise?.JDE != actual.Rise?.JDE
                || mean.Transit?.JDE != actual.Transit?.JDE
                || mean.Set?.JDE != actual.Set?.JDE);
        }

        [Fact]
        public void JupiterVenusOccultation_ReturnsRiseTransitSetTimes()
        {
            // Historical Jupiter-Venus close approach on February 15, 1570 (proleptic Gregorian).
            Moment start = new(1570, 02, 15, 0, 0);

            // Paris FR coordinates
            var latitude = new Degrees(48.8566);
            var longitude = new Degrees(2.3522);

            CelestialBody jupiter = CelestialBody.FromPlanet(PlanetName.Jupiter, start);
            RiseTransitSetTimes jupiterTimes = RiseTransitSetCalculator.Calculate(
                jupiter,
                start,
                latitude,
                longitude);
            Assert.NotNull(jupiterTimes.Rise);
            Assert.NotNull(jupiterTimes.Transit);
            Assert.NotNull(jupiterTimes.Set);

            CelestialBody venus = CelestialBody.FromPlanet(PlanetName.Venus, start);
            RiseTransitSetTimes venusTimes = RiseTransitSetCalculator.Calculate(
                venus,
                start,
                latitude,
                longitude);
            Assert.NotNull(venusTimes.Rise);
            Assert.NotNull(venusTimes.Transit);
            Assert.NotNull(venusTimes.Set);

            // Horizons DE441, 5 February Julian, Paris, one-minute UT1 event search;
            // Jupiter reference is for the Jupiter-system barycenter.
            DateTime referenceJupiter = new(1570, 2, 15, 10, 28, 0, DateTimeKind.Utc);
            DateTime referenceVenus = new(1570, 2, 15, 10, 28, 0, DateTimeKind.Utc);
            Assert.InRange(Math.Abs((jupiterTimes.Transit.Value.ToDateTime() - referenceJupiter).TotalMinutes), 0, 2);
            Assert.InRange(Math.Abs((venusTimes.Transit.Value.ToDateTime() - referenceVenus).TotalMinutes), 0, 2);
        }
    }
}
