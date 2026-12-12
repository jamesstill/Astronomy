using SquareWidget.Astronomy.Core.CelestialObjects.Planets.MeanOrbitalElements;
using SquareWidget.Astronomy.Core.CelestialObjects.Planets.SphericalLBRCoordinates;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.CelestialObjects.Planets
{
    public class Neptune : Planet
    {
        public Neptune(Moment moment) : base(moment)
        {
            OrbitalElements = OrbitalElementsBuilder.Create(this);
            SphericalCoordinates = SphericalCoordinatesBuilder.Create(this);
        }
    }
}
