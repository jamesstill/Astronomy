using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Models
{
    public readonly record struct LunarEclipseCircumstances(
        LunarEclipseType Type,
        Moment MaximumEclipse,
        Moment? PenumbralBegin,
        Moment? PenumbralEnd,
        Moment? PartialBegin,
        Moment? PartialEnd,
        Moment? TotalBegin,
        Moment? TotalEnd,
        double PenumbralMagnitude,
        double UmbralMagnitude);
}
