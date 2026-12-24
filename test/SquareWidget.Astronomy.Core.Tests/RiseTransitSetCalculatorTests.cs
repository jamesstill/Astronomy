using SquareWidget.Astronomy.Core.Calculators;
using SquareWidget.Astronomy.Core.CelestialObjects;
using SquareWidget.Astronomy.Core.CelestialObjects.Planets;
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
        public void JupiterVenusOccultation_ReturnsRiseTransitSetTimes()
        {
            Moment start = new(1570, 02, 15, 0, 0);

            // Paris FR coordinates
            var latitude = new Degrees(48.8566);
            var longitude = new Degrees(2.3522);

            // Jupiter and Venus will be in occultation on this date,
            // but the rise, transit, and set times should still be calculable.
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
