using SquareWidget.Astronomy.Core.CelestialObjects.Moons;
using SquareWidget.Astronomy.Core.CelestialObjects.Planets;
using SquareWidget.Astronomy.Core.CelestialObjects.Stars;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.CelestialObjects
{
    public sealed class CelestialBody
    {
        private CelestialBody(
            Moment moment,
            Sun? sun = null,
            Moon? moon = null,
            Planet? planet = null)
        {
            Moment = moment;
            Sun = sun;
            Moon = moon;
            Planet = planet;
        }

        public Moment Moment { get; }
        public Sun? Sun { get; }
        public Moon? Moon { get; }
        public Planet? Planet { get; }

        public static CelestialBody FromSun(Moment moment) =>
            new(moment, sun: new Sun(moment));

        public static CelestialBody FromMoon(Moment moment) =>
            new(moment, moon: new Moon(moment));

        public static CelestialBody FromPlanet(string planetName, Moment moment) =>
            new(moment, planet: PlanetFactory.Create(planetName, moment));
    }
}
