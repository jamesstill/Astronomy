using System;
using System.Collections.Generic;
using SquareWidget.Astronomy.Core.CelestialObjects.Planets.MeanOrbitalElements;
using SquareWidget.Astronomy.Core.CelestialObjects.Planets.SphericalLBRCoordinates;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.CelestialObjects.Planets
{
    public class Saturn : Planet
    {
        public Saturn(Moment moment) : base(moment) 
        {
            OrbitalElements = OrbitalElementsBuilder.Create(this);
            SphericalCoordinates = SphericalCoordinatesBuilder.Create(this);
        }

    }
}
