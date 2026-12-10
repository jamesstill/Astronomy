using SquareWidget.Astronomy.Core.Calculators;
using SquareWidget.Astronomy.Core.Models;

IReadOnlyList<LunarEclipseCircumstances> eclipses = LunarEclipseCalculator.Calculate(2022);

foreach(var eclipse in eclipses)
{
    Console.WriteLine($"Type: {eclipse.Type}");
    Console.WriteLine($"Maximum Eclipse: {eclipse.MaximumEclipse}");
    Console.WriteLine($"Penumbral Begin: {eclipse.PenumbralBegin}");
    Console.WriteLine($"Penumbral End: {eclipse.PenumbralEnd}");
    Console.WriteLine($"Partial Begin: {eclipse.PartialBegin}");
    Console.WriteLine($"Partial End: {eclipse.PartialEnd}");
    Console.WriteLine($"Total Begin: {eclipse.TotalBegin}");
    Console.WriteLine($"Total End: {eclipse.TotalEnd}");
    Console.WriteLine($"Penumbral Magnitude: {eclipse.PenumbralMagnitude}");
    Console.WriteLine($"Umbral Magnitude: {eclipse.UmbralMagnitude}");
    Console.WriteLine();
}


