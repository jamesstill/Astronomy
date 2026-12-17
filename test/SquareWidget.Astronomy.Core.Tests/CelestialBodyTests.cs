using SquareWidget.Astronomy.Core.CelestialObjects;
using SquareWidget.Astronomy.Core.CelestialObjects.Planets;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Tests
{
    public class CelestialBodyTests
    {
        [Fact]
        public void FromSun_ComposesSunAtRequestedMoment()
        {
            Moment moment = new(2024, 1, 15, 12, 30, 15);

            CelestialBody body = CelestialBody.FromSun(moment);

            Assert.Equal(moment, body.Moment);
            Assert.NotNull(body.Sun);
            Assert.Null(body.Moon);
            Assert.Null(body.Planet);

            Assert.InRange((double)body.Sun!.MeanLongitude, 0.0, 360.0);
        }

        [Fact]
        public void FromMoon_ComposesMoonAtRequestedMoment()
        {
            Moment moment = new(2024, 1, 15, 12, 30, 15);

            CelestialBody body = CelestialBody.FromMoon(moment);

            Assert.Equal(moment, body.Moment);
            Assert.Null(body.Sun);
            Assert.NotNull(body.Moon);
            Assert.Null(body.Planet);
            Assert.True(body.Moon.GeocentricDistanceKilometers > 0);
        }

        [Fact]
        public void FromPlanet_ComposesPlanetFactoryResultAtRequestedMoment()
        {
            Moment moment = new(2024, 1, 15, 12, 30, 15);

            CelestialBody body = CelestialBody.FromPlanet(PlanetName.Earth, moment);

            Assert.Equal(moment, body.Moment);
            Assert.Null(body.Sun);
            Assert.Null(body.Moon);
            Assert.IsType<Earth>(body.Planet);
            Assert.Equal(moment, body.Planet.Moment);
        }

        [Fact]
        public void FromPlanet_PreservesPlanetFactoryInvalidNameFailure()
        {
            Moment moment = new(2024, 1, 15);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                CelestialBody.FromPlanet("Pluto", moment));
        }

    }
}
