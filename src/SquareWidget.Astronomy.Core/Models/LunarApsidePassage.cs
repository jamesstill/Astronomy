using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Models
{
    /// <summary>
    /// A lunar perigee or apogee passage and its geocentric distance.
    /// </summary>
    /// <param name="Type">Whether the passage is a perigee or apogee.</param>
    /// <param name="PassageMoment">The estimated UTC moment of the passage.</param>
    /// <param name="Distance">The geocentric distance in astronomical units.</param>
    public readonly record struct LunarApsidePassage(
        LunarApsideType Type,
        Moment PassageMoment,
        AstronomicalUnits Distance);
}
