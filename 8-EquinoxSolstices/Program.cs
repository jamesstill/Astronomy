/*
    8-EquinoxSolstices/Program.cs

    Code sample to demonstrate the use of the EquinoxSolsticeCalculator 
    class to calculate the dates and times of equinoxes and solstices for 
    a given year.

*/

using System.Globalization;
using SquareWidget.Astronomy.Core.Calculators;
using SquareWidget.Astronomy.Core.Models;

IReadOnlyList<SeasonalEvent> events = EquinoxSolsticeCalculator.Calculate(2027);

Console.WriteLine("{0,-10} {1}", "Season", "Date and time (UTC)");
Console.WriteLine("-------------------------------------------------------------");

foreach (SeasonalEvent seasonalEvent in events)
{
    string season = seasonalEvent.Type switch
    {
        SeasonalEventType.VernalEquinox => "Spring",
        SeasonalEventType.SummerSolstice => "Summer",
        SeasonalEventType.AutumnalEquinox => "Autumn",
        SeasonalEventType.WinterSolstice => "Winter",
        _ => throw new ArgumentOutOfRangeException(nameof(seasonalEvent.Type), seasonalEvent.Type, null)
    };

    string dateTimeUtc = seasonalEvent.EventMoment
        .ToDateTime()
        .ToString("dddd, MMMM d, yyyy HH:mm:ss 'UTC'", CultureInfo.InvariantCulture);

    Console.WriteLine("{0,-10} {1}", season, dateTimeUtc);
}
