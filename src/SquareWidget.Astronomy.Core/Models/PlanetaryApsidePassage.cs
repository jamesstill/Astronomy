using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Models
{
    /// <summary>
    /// A planetary perihelion or aphelion passage and its heliocentric distance.
    /// </summary>
    /// <param name="PlanetName">Planet identifier from <see cref="SquareWidget.Astronomy.Core.PlanetName"/>.</param>
    /// <param name="Type">Whether the passage is perihelion or aphelion.</param>
    /// <param name="PassageMoment">Moment of the passage.</param>
    /// <param name="HeliocentricDistance">Distance from the planet to the Sun at passage.</param>
    public readonly record struct PlanetaryApsidePassage(
        string PlanetName,
        PlanetaryApsideType Type,
        Moment PassageMoment,
        AstronomicalUnits HeliocentricDistance);
}
