using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Models
{
    /// <summary>
    /// A seasonal equinox or solstice and its occurrence time.
    /// </summary>
    /// <param name="Type">The seasonal milestone.</param>
    /// <param name="EventMoment">The estimated UTC moment of the milestone.</param>
    public readonly record struct SeasonalEvent(
        SeasonalEventType Type,
        Moment EventMoment);
}
