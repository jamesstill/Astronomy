using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Models
{
    /// <summary>
    /// Rise, transit, and set event times with a horizon-crossing state for the requested interval.
    /// </summary>
    /// <param name="State">Horizon behavior during the requested interval.</param>
    /// <param name="Rise">The first rise time in the interval, or <see langword="null"/> if absent.</param>
    /// <param name="Transit">The first transit time in the interval, or <see langword="null"/> if absent.</param>
    /// <param name="Set">The first set time in the interval, or <see langword="null"/> if absent.</param>
    public readonly record struct RiseTransitSetResult(
        HorizonCrossingState State,
        Moment? Rise,
        Moment? Transit,
        Moment? Set)
    {
        /// <summary>Gets the event times without the horizon-crossing classification.</summary>
        public RiseTransitSetTimes Times => new(Rise, Transit, Set);
    }
}
