using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Models
{
    /// <summary>
    /// Represents the rise, transit, and set times of a celestial object.
    /// </summary>
    /// <param name="Rise">The rise time, or <see langword="null"/> if it is not available.</param>
    /// <param name="Transit">The transit time, or <see langword="null"/> if it is not available.</param>
    /// <param name="Set">The set time, or <see langword="null"/> if it is not available.</param>
    public readonly record struct RiseTransitSetTimes(
        Moment? Rise,
        Moment? Transit,
        Moment? Set);
}
