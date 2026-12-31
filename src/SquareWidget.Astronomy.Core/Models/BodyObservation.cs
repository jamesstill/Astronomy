using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core
{
    /// <summary>
    /// Apparent geocentric equatorial coordinates and optional horizontal parallax at one moment.
    /// </summary>
    /// <param name="EquatorialCoordinates">Apparent geocentric equatorial coordinates of the body.</param>
    /// <param name="HorizontalParallax">Optional horizontal parallax used to compute the topocentric position.</param>
    public readonly record struct BodyObservation(
        EquatorialCoordinates EquatorialCoordinates,
        Degrees? HorizontalParallax = null);
}
