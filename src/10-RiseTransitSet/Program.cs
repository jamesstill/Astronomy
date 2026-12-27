using System.Globalization;
using SquareWidget.Astronomy.Core;
using SquareWidget.Astronomy.Core.Calculators;
using SquareWidget.Astronomy.Core.CelestialObjects;
using SquareWidget.Astronomy.Core.Models;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

TimeZoneInfo pacific = TimeZoneInfo.FindSystemTimeZoneById("Pacific Standard Time");
DateTime localToday = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, pacific);
DateTime localMidnight = localToday.Date;
DateTime utcMidnight = TimeZoneInfo.ConvertTimeToUtc(
    DateTime.SpecifyKind(localMidnight, DateTimeKind.Unspecified), pacific);
DateTime utcNextMidnight = TimeZoneInfo.ConvertTimeToUtc(
    DateTime.SpecifyKind(localMidnight.AddDays(1), DateTimeKind.Unspecified), pacific);

Moment start = new(utcMidnight);
Moment end = new(utcNextMidnight);
CelestialBody body = CelestialBody.FromPlanet(PlanetName.Jupiter, start);

// Corvallis OR coordinates
var latitude = new Degrees(44.5646);
var longitude = new Degrees(-123.2620);

RiseTransitSetTimes times = RiseTransitSetCalculator.Calculate(body, start, end, latitude, longitude);

Console.WriteLine($"Jupiter rise, transit, and set for Corvallis, OR on {localToday:yyyy-MM-dd}:");
PrintTime("Rise", times.Rise, pacific);
PrintTime("Transit", times.Transit, pacific);
PrintTime("Set", times.Set, pacific);

// Historical Jupiter-Venus close approach on February 15, 1570 (proleptic Gregorian).
start = new(1570, 02, 15, 0, 0);

// Paris FR coordinates
latitude = new Degrees(48.8566);
longitude = new Degrees(2.3522);

CelestialBody jupiter = CelestialBody.FromPlanet(PlanetName.Jupiter, start);
times = RiseTransitSetCalculator.Calculate(jupiter, start, latitude, longitude);

Console.WriteLine(Environment.NewLine);
Console.WriteLine($"Jupiter rise, transit, and set for Paris, FR on {start.ToDateTime():yyyy-MM-dd}:");
PrintTime("Rise", times.Rise, pacific);
PrintTime("Transit", times.Transit, pacific);
PrintTime("Set", times.Set, pacific);

CelestialBody venus = CelestialBody.FromPlanet(PlanetName.Venus, start);
times = RiseTransitSetCalculator.Calculate(venus, start, latitude, longitude);

Console.WriteLine(Environment.NewLine);
Console.WriteLine($"Venus rise, transit, and set for Paris, FR on {start.ToDateTime():yyyy-MM-dd}:");
PrintTime("Rise", times.Rise, pacific);
PrintTime("Transit", times.Transit, pacific);
PrintTime("Set", times.Set, pacific);

static void PrintTime(string label, Moment? moment, TimeZoneInfo timeZone)
{
    if (!moment.HasValue)
    {
        Console.WriteLine($"{label}: Not found");
        return;
    }

    DateTime utc = moment.Value.ToDateTime();
    DateTime pacific = TimeZoneInfo.ConvertTimeFromUtc(utc, timeZone);
    Console.WriteLine($"{label}: {pacific.ToString("yyyy-MM-dd h:mm:ss tt", CultureInfo.InvariantCulture)} PST (UTC: {moment})");
}
