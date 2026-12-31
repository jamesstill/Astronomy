# Repository

This repository is home to the `SquareWidget.Astronomy.Core` code library project. This project is licensed under the [GNU GPLv3](LICENSE.txt) and maintained by James Still who hosts the [SquareWidget](https://squarewidget.com) blog. 

## SquareWidget.Astronomy.Core

SquareWidget.Astronomy.Core is a code library for .NET that supports common astronomical calculations and algorithms. 

## Package Compatibility

`SquareWidget.Astronomy.Core` is built for both .NET 10 and .NET 11:

- `net10.0`
- `net11.0`

The library uses only the .NET base class library and has no third-party runtime dependencies.

# Basic Usage
## Moment

A `Moment` represents UTC calendar components and exposes JDE/JD, MJD, day D, and century T values. All calendar components use the proleptic Gregorian calendar, including dates before the 1582 reform, consistent with .NET `DateTime`. Years use astronomical numbering (year 0 is 1 BCE). Convert historical Julian-calendar dates to Gregorian dates before constructing a `Moment`; for example, 5 February 1570 Julian is 15 February 1570 Gregorian. This is a breaking change from the previous mixed-calendar behavior. Julian Day conversion supports Gregorian years starting at -4799, within the SOFA conversion range; `ToDateTime`, `AddDays`, and `AddHours` support years 1 through 9999.

Instantiate a `Moment` with a `DateTime` down to the optional millisecond.
```
DateTime d = new(2024, 1, 31);
Moment m = new(d);
Console.WriteLine(m.ToString()); // 2024-01-31 00:00:00Z
``` 
You can pass in a decimal value for the day and its time.
```
Moment m = new(1957, 10, 4.812);
Console.WriteLine(m.ToString()); // 1957-10-04 19:29:17Z
```
Or the Julian Day Ephemeris (JD/JDE).
```
Moment m = new(2436116.3120023147);
Console.WriteLine(m.ToString()); // 1957-10-04 19:29:16Z
```
A `Moment` will also return a JDE, a modified JDE, Day D, and the Time T from the J2000.0 epoch.
```
Moment m = new(1957, 10, 4, 7, 29, 17);
double jde = m.JDE;   //  2436115.8120023147
double mjd = m.MJD;   // 36115.31200231472
double dayd = m.DayD; // -15429.18799768528
double t = m.T;       // -0.42242814504271814
```

### Moment and Terrestrial Time

For algorithms that evaluate orbital and lunar ephemerides in Terrestrial Time (TT), use `ToTerrestrialTime()`:

```
Moment utc = new(2024, 1, 1, 0, 0);
Moment terrestrialTime = utc.ToTerrestrialTime();

Console.WriteLine(utc.JDE);
Console.WriteLine(terrestrialTime.JDE);
```

`ToTerrestrialTime()` adds the library's year-based `DeltaT.GetValue(utc.Year)` approximation. It treats UTC as UT1, so it is appropriate for examples and moderate-accuracy calculations but not precision timing. Sidereal time and topocentric calculations should continue to use the original UTC `Moment` for the local/Greenwich sidereal-time calculation.


## Units of Measure
It is necessary to have units of measure for celestial calculations and to be able to convert easily between them. We looked at the `Moment` struct above. Others include:

- Astronomical Units
- Atmospheric Refraction
- Degrees
- Delta T
- Ecliptical Coordinates
- Equitorial Coordinates
- Horizontal Coordinates
- Light Time
- Moment
- Moon
- Radians
- Right Ascension
- Sexagesimal Angle
- Sidereal Time
- TopocentricParallax

### Coordinate Corrections

`AtmosphericRefraction` applies Bennett's deterministic altitude correction to `HorizontalCoordinates`, preserving azimuth and obliquity. It accepts observed altitudes from -1° through 90° (correction tapers to zero near the zenith), pressure from 0 to 1200 hPa, and temperatures above absolute zero.

`TopocentricParallax.ToTopocentric` adjusts mean geocentric `EquitorialCoordinates` using a `Moment`, observer latitude and east-positive longitude, elevation in meters, and the object's horizontal parallax. It uses Greenwich mean sidereal time and an Earth ellipsoid approximation. Use `TopocentricParallax.ToTopocentricApparent` for apparent coordinates; it uses Greenwich apparent sidereal time. Both transformations return coordinate values and do not maintain observing state.

Longitude is east-positive: USNO-style west longitude must be entered as `new SexigesimalAngle(-77, 3, 56)`.

### Degrees and Radians
A `Degree` struct can be instantiated in several ways.
```
Degrees d = new(23.4328); // decimal degrees
Degrees d = new(r);       // Radian struct

SexigesimalAngle δ = new(-6, 43, 11.61); // DMS
Degrees d = new(δ);
```
In most units of measure `ToString()` is overridden for display purposes. 
```
Degrees d = new(23.4328);
Console.WriteLine(d.ToString()); // 23°.4328
```
Units can also be converted to other units.
```
Radians r = d.ToRadians(); // calling method to get radians
Radians r = new(d);        // or pass in the object itself

Radians r = new(0.40897951296);
Degrees d = new(r);
Console.WriteLine(d.ToString()); // 23°.43279
```
Very large angles for `Degrees` and `Radians` can be reduced to the [0, 360] range. Functions can be chained to produce the desired conversion and output.
```
Degrees d = new(25487.1873);
Console.WriteLine(d.ToReducedAngle().ToString()); // 287°.187300

Radians r = new(d);
Console.WriteLine("r0: " +  r.ToString());                    // 444.8353354
Console.WriteLine(r.ToReducedAngle().ToString());             //   5.0123639
Console.WriteLine(r.ToReducedAngle().ToDegrees().ToString()); // 287°.187300
```
### Right Ascension

A `RightAscension` handles hours, minutes and seconds (HMS).
```
// passing in HMS
RightAscension ra = new(12, 37, 27);
Console.WriteLine(ra.ToString());   // 12h 37m 27s

// passing decimal degrees
RightAscension ra = new(189.3625);
Console.WriteLine(ra.ToString()); // 12h 37m 27s
```
### Sexagesimal Angle

A `SexagesimalAngle` represents degrees, arcminutes, and arcseconds (DMS).
```
SexigesimalAngle a = new(34, 10, 49);
Console.WriteLine(a.ToString());      // +34° 10' 49"
```
If the angle is negative pass the sign in with any value > 0. Do not pass in `-0` as this will fail.
```
SexigesimalAngle a = new(-0, 13, 49);   // NO!
SexigesimalAngle a = new(-0, -13, 49);  // NO!

SexigesimalAngle a = new(0, -13, 49);   // YES
SexigesimalAngle a = new(0, 0, -49);    // YES

// Example Display Output
SexigesimalAngle a = new(0, -13, 49);
Console.WriteLine(a.ToString());        // -13' 49"
```

### Sidereal Time

`SiderealTime` models [sidereal time](https://squarewidget.com/astronomical-calculations-sidereal-time/) for a given moment and location. You pass in a `Moment` to initialize the object. Note that the time component should always be in UTC. Using local time will produce incorrect results.

```
Moment moment = new Moment(DateTime.UtcNow);
SiderealTime st = new(moment);
```
Once initialized, the object has two properties for obtaining Greenwich Mean Sidereal Time (GMST) and Greenwich Apparent Sidereal Time (GAST).

```
Moment moment = new Moment(DateTime.UtcNow);
SiderealTime st = new(moment);
RightAscension gmst = new(st.GreenwichMean);
RightAscension gast = new(st.GreenwichApparent);
```

To get the LMST or LAST you must know the observer's longitude L:

```
DateTime datetime = new DateTime(2024, 7, 4, 21, 0, 0); // UTC
Moment moment = new(datetime);
SiderealTime st = new(moment);
SexigesimalAngle L = new(-77, 3, 56); // U.S. Naval Observatory, east-positive longitude
RightAscension ra = st.ToLocalMean(L);

Console.WriteLine(ra.ToString()); // displays: 13h 43m 12.822912s
```
Call `ToHourAngle` with both the observer's longitude L and an object's apparent equatorial right ascension α for the local mean hour angle H:
```
Degrees H = st.ToHourAngle(L, α);
```
### Coordinate Systems

Three coordinate systems have been implemented: *horizontal*, *equatorial* and *ecliptical*. 

Suppose we want to model Pollux (β Gem) using an `EquitorialCoordinates`:
```
// Pollux (β Gem)
RightAscension α = new(7, 45, 18.946);
SexigesimalAngle δ = new(28, 01, 34.26);
Degrees ε = new(23.4392911);

EquitorialCoordinates eqc = new(δ, α, ε);

Console.WriteLine(eqc.α.ToString()); // 7h 45m 18.946s
Console.WriteLine(eqc.δ.ToString()); // +28° 1' 34.26"
```
You can convert between equatorial and ecliptical coordinate systems:
```
EquitorialCoordinates eqc = new(δ, α, ε);
EclipticalCoordinates ec = eqc.ToΕclipticCoordinates();

Console.WriteLine(ec.λ.ToDegrees().ToReducedAngle().ToString()); // 113°.21
Console.WriteLine(ec.β.ToDegrees().ToString());                  //   6°.68
```
`HorizontalCoordinates` (Alt-Az) are more involved in that they require the observer's latitude and longitude and the object's equatorial coordinates at a moment in time. Suppose we want to know the Altitude (h) and Azimuth (A) of Venus from the U. S. Naval Observatory at 1987 Apr 10 at 19:21 UTC. See the code sample **5-HorizontalCoordinates** on [GitHub](https://github.com/jamesstill/Astronomy) for a more detailed implementation. 
```
DateTime datetime = new(1987, 4, 10, 19, 21, 0);
Moment moment = new Moment(datetime);

// U.S. Naval Observatory
SexigesimalAngle L = new(-77, 3, 56);  // east-positive longitude; -77° west
SexigesimalAngle φ = new(38, 55, 17);  // latitude

// Earth's obliquity of the ecliptic
Earth earth = new(moment);
SexigesimalAngle ε = earth.MeanObliquity;

// Venus apparent equatorial coordinates
RightAscension α = new(23, 9, 16.641);
SexigesimalAngle δ = new(-6, 43, 11.61);
EquitorialCoordinates eqc = new(δ, α, ε.ToDegrees());

// construct the horizontal coordinates
HorizontalCoordinates hc = new(moment, φ, L, eqc);

// correct for atmospheric refraction with values for pressure and temperature
double pressure = 1010.0;  // hPa
double temperature = 10.0; // Celsius
HorizontalCoordinates hca = AtmosphericRefraction.Correct(hc, pressure, temperature);

Console.WriteLine("Venus Alt h: " + hca.h.ToString());
Console.WriteLine("Venus  Az A: " + hca.A.ToString());

/* Displays:

Venus Az A : 68°.03429263870905
Venus Alt h: 15°.185013554411922
*/

```
`HorizontalCoordinates` has a function to convert Alt-Az to equatorial coordinates:
```
EquitorialCoordinates ec = hc.ToEquitorialCoordinates(moment, φ, L);

Console.WriteLine("Venus α: " + ec.α.ToString());
Console.WriteLine("Venus δ: " + ec.δ.ToString());

/* Displays: 

Venus α: 23h 9m 16.641s
Venus δ: -6° 43' 11.61"
*/
```

## Planets

You can instantiate a planet with the `new` operator or use the factory method. You must pass in a `Moment` struct either way.
```
DateTime datetime = new(2028, 7, 1);
Moment moment = new(datetime);

// using new operator
Earth earth = new(moment);

// using factory method for polymorphism
Planet earth = PlanetFactory.Create(PlanetName.Earth, moment);
```
Once you have a planet you can get that planet's orbital (Keplerian) elements. Suppose I want to know the mean, eccentric and true anomalies of Mars on 1 Jul 2028:
```
DateTime datetime = new(2028, 7, 1, 0, 0, 0);
Moment moment = new(datetime);

Planet planet = PlanetFactory.Create(PlanetName.Mars, moment);
OrbitalElements oe = planet.OrbitalElements;

string planetName = planet.GetType().Name;
string d = datetime.ToShortDateString();
string M = oe.M.ToReducedAngle().ToString();
string E = oe.E.ToDegrees().ToReducedAngle().ToString();
string v = oe.v.ToDegrees().ToReducedAngle().ToString();

Console.WriteLine($"{planetName} on {d}");
Console.WriteLine($"Mean anomaly (MA) of {M}");
Console.WriteLine($"Eccentric anomaly (EC) of {E}");
Console.WriteLine($"True anomaly (TA) of {v}");

/* Displays:
 
Mars on 7/1/2028
Mean anomaly (MA) of 73°.64204662016618
Eccentric anomaly (EC) of 78°.89475302840492
True anomaly (TA) of 84°.20292912028344
*/
```
A planet has its heliocentric spherical coordinates LBR in a `SphericalCoordinates` object:
```
DateTime datetime = new(2028, 7, 1, 0, 0, 0);
Moment moment = new(datetime);

Planet planet = PlanetFactory.Create(PlanetName.Mars, moment);
SphericalCoordinates sc = planet.SphericalCoordinates;

Console.WriteLine($"{planetName} on {d}");
Console.WriteLine("L: " + sc.L.ToDegrees().ToReducedAngle().ToString());
Console.WriteLine("B: " + sc.B.ToDegrees().ToReducedAngle().ToString()); 
Console.WriteLine("R: " + sc.R.ToString());

/* Displays:
 
Mars on 7/1/2028
L: 60°.810047542251596
B: 0°.354134695931737
R: 1.4962191891309637
*/
```

## Calculators
Calculators are standalone static classes used to compute an output. All calculators have a method `Calculate` that expect one or more arguments and when called return the calculated results.

### Rise, Transit, and Set Calculator
`RiseTransitSetCalculator` accepts a `CelestialBody` for convenient Sun, Moon, and planet calculations. It returns the first events within a half-open UTC interval `[start, end)`; events outside the interval, including circumpolar rise or set events, are `null`. Defaults use Meeus's apparent horizon conventions: -0.8333 degrees for the Sun, `0.7275 * horizontalParallax - 0.5667` degrees for the Moon, and -0.5667 degrees for planets. Supply `horizonAltitude` to override the default. Use `CalculateWithStatus` when you also need a `HorizonCrossingState`: `Circumpolar` means there were no rise or set events and the body remained above the selected horizon for the entire interval; `NeverRises` means it remained below. These are interval-specific classifications, not predictions beyond the requested window. Transit is reported independently when it occurs.

For caller-defined ephemerides and thresholds, pass an observation function that returns geocentric apparent equatorial coordinates and optional horizontal parallax. A supplied parallax applies topocentric correction using the observer's latitude, longitude, and optional elevation. The caller chooses `defaultHorizonAltitude` (0 degrees for geometric crossings or about -0.5667 degrees for standard refraction); `horizonAltitude` can override it to include a custom refraction or semidiameter convention. The observation function is evaluated repeatedly at candidate UTC moments and should return the position for the requested moment.

```csharp
RiseTransitSetTimes events = RiseTransitSetCalculator.Calculate(
    moment => new BodyObservation(
        GetGeocentricApparentCoordinates(moment),
        GetHorizontalParallax(moment)),
    new Degrees(-0.5667),
    start,
    end,
    latitude,
    longitude,
    elevationMeters: 1200);
```

### Nutation Calculator
The Nutation Calculator returns the Earth's nutation components for a given `DateTime`. The algorithm uses periodic terms taken from the [IAU SOFA](https://iausofa.org) system.
```
DateTime datetime = new(1987, 4, 10);
Nutation n = NutationCalculator.Calculate(datetime);

string d = datetime.ToShortDateString(); // culture en-US
string ΔΨ = n.ΔΨ.ToString();
string Δε = n.Δε.ToString();
string ε = n.ε.ToString();

Console.WriteLine($"Nutation on {d}");
Console.WriteLine($"Nutation in longitude: {ΔΨ}");
Console.WriteLine($"Nutation in obliquity: {Δε}");
Console.WriteLine($"True obliquity of the ecliptic: {ε}");

/* Displays:
 
Nutation on 4/10/1987
Nutation in longitude: -3.84084252"
Nutation in obliquity: +9.4936372"
True obliquity of the ecliptic: +23° 26' 36.87640248"
*/
```
### Geocentric Position Calculator
The `GeocentricPositionCalculator` expects a `DateTime` and a planet name (target body). It returns a `GeocentricPosition` object with ecliptical and equatorial coordinates, true distance, and apparent distance (in AU).
```
DateTime datetime = new(1992, 12, 20);
string planetName = PlanetName.Venus;
GeocentricPosition gp = GeocentricPositionCalculator.Calculate(datetime, planetName);

EclipticalCoordinates ec = gp.EclipticalCoordinates;
Degrees longitude = ec.λ.ToDegrees().ToReducedAngle();
Degrees latitude = ec.β.ToDegrees();
EquitorialCoordinates eqc = gp.EquitorialCoordinates;
AstronomicalUnits Δt = gp.Δt;
AstronomicalUnits Δa = gp.Δa;

string d = datetime.ToShortDateString(); // culture en-US

Console.WriteLine($"Geocentric position of {planetName} on {d}");        
Console.WriteLine($"Ecliptical coordinates longitude {longitude} and latitude {latitude}");
Console.WriteLine($"True distance to Earth is {Δt} (AU) and apparent distance is {Δa} (AU)");
Console.WriteLine($"Equitorial coordinates RA {eqc.α} and declination {eqc.δ}");

/* Displays:
 
Geocentric position of Venus on 12/20/1992
Ecliptical coordinates longitude 313°.0855 and latitude -2°.0847
True distance to Earth is 0.91085 (AU) and apparent distance is 0.91095 (AU)
Equitorial coordinates RA 21h 4m 42.46s and declination -18° 53' 12.07"
*/
```
### Saturn's Ring Position Angle Calculator
Use this calculator to find the geocentric position angle of Saturn's rings, as measured from the northern celestial pole towards the East, on a given `DateTime`. The calculator expects a `GeocentricPosition` of Saturn as an argument along with a `DateTime`.
```
DateTime datetime = new(1992, 12, 16);
string planetName = PlanetName.Saturn;

GeocentricPosition gp = GeocentricPositionCalculator.Calculate(datetime, planetName);
Degrees p = SaturnRingPositionAngleCalculator.Calculate(gp, datetime);

string d = datetime.ToShortDateString(); // culture en-US

Console.WriteLine($"The position angle P of Saturn's rings on {d} is {p}");

/* Displays:
 
The position angle P of Saturn's rings on 12/16/1992 is 6°.7404
*/
```
### Sundial Calculator
This calculator takes any latitude and returns the hour angles for a horizontal sundial in the range 6 AM to 6 PM. Solar noon will always be 0. The calculator expects the latitude as a `Degrees` object and returns a `List<SundialAngle>` where each `SundialAngle` has an hour (in 24-hour time) and a degree value. See my blog entry [Let's Make a Sundial](https://squarewidget.com/lets-make-a-sundial/) for a detailed explanation.

```
SexigesimalAngle latitude = new(51, 30, 26); // London UK
Degrees d = latitude.ToDegrees();

List<SundialAngle> hourAngles = SundialCalculator.Calculate(d);

Console.WriteLine($"Latitude: {d}");
foreach (SundialAngle ha in hourAngles)
{
    Console.WriteLine(ha.ToString());
}

/* Displays:

Latitude: 51°.50
6 AM: -90.00
7 AM: -71.10
8 AM: -53.58
9 AM: -38.04
10 AM: -24.31
11 AM: -11.84
12 Solar Noon: 0.00
1 PM: 11.84
2 PM: 24.31
3 PM: 38.04
4 PM: 53.58
5 PM: 71.10
6 PM: 90.00
*/
```

### Moon Geocentric Position

Use `Moon` with a UTC `Moment` to calculate the Moon's geocentric position and horizontal parallax. The Moon implementation follows the periodic series in Meeus, Chapter 47, and returns values for both mean and apparent equinoxes:

```
using SquareWidget.Astronomy.Core.CelestialObjects.Moons;

Moment moment = new(2024, 1, 1, 0, 0);
Moon moon = new(moment);

EclipticalCoordinates meanEcliptic = moon.GeocentricEclipticalCoordinates;
EquitorialCoordinates meanEquatorial = moon.GeocentricEquitorialCoordinates;
EquitorialCoordinates apparentEquatorial = moon.ApparentEquitorialCoordinates;

Console.WriteLine($"Distance: {moon.GeocentricDistanceKilometers:F1} km");
Console.WriteLine($"Horizontal parallax: {moon.HorizontalParallax}");
Console.WriteLine($"Mean RA/Dec: {meanEquatorial.α}, {meanEquatorial.δ}");
Console.WriteLine($"Apparent RA/Dec: {apparentEquatorial.α}, {apparentEquatorial.δ}");
```

`Moon` evaluates the periodic series at TT. `Moment.ToTerrestrialTime()` uses the library's approximate year-based ΔT estimate and treats UTC as UT1. The position includes nutation in `ApparentEclipticalCoordinates` and `ApparentEquitorialCoordinates`; `Nutation` exposes the applied ΔΨ and Δε values. The implementation is intended for library and example use, not high-precision ephemeris predictions.

`ApparentEquitorialCoordinates`, distance, and horizontal parallax can be used directly with the topocentric transform:

```
SexigesimalAngle latitude = new(38, 55, 17);
SexigesimalAngle longitude = new(-77, 3, 56); // east-positive, so negative is west

EquitorialCoordinates topocentric = TopocentricParallax.ToTopocentricApparent(
    moon.ApparentEquitorialCoordinates,
    moment,
    latitude.ToDegrees(),
    longitude.ToDegrees(),
    81.0,
    moon.HorizontalParallax);
```

### Moon Phase Calculator
This calculator takes any `DateRange` and returns a `List<MoonPhase>` of all New, First Quarter, Full, and Last Quarter phases within the date range. The algorithm looks for the first New Moon so it will back date as needed. See my blog entry [Calculate New Moon Dates](https://squarewidget.com/calculate-new-moon-dates/) for more information.

To call the calculator build a `DateRange` and pass it into the `MoonPhaseDatesCalculator`:
```
DateOnly startDate = new(2001, 1, 1);
DateOnly endDate = new(2001, 3, 31);
DateRange dateRange = new(startDate, endDate);

List<MoonPhase> list = MoonPhaseDatesCalculator.Calculate(dateRange);

Console.WriteLine("{0,-10} {1,-14} {2}", "Date", "Moon Phase", "Peak Time (UTC)");

foreach (var item in list)
{
    DateTime peakTime = item.Moment.ToDateTime();
    Console.WriteLine("{0,-10} {1,-14} {2:HH:mm}",
        peakTime.ToString("MM/dd/yyyy"), item.PhaseName, peakTime);
}

/* Displays:

Date       Moon Phase     Peak Time (UTC)
01/02/2001 First Quarter  22:31
01/09/2001 Full Moon      20:24
01/16/2001 Last Quarter   12:34
01/24/2001 New Moon       13:06
02/01/2001 First Quarter  14:02
02/08/2001 Full Moon      07:11
02/15/2001 Last Quarter   03:23
02/23/2001 New Moon       08:21
03/03/2001 First Quarter  02:03
03/09/2001 Full Moon      17:23
03/16/2001 Last Quarter   20:45
03/25/2001 New Moon       01:21

*/

```

### Solar Eclipse Calculator
The `SolarEclipseCalculator` takes a `DateRange` and returns an `IEnumerable<SolarEclipse>` of all eclipses within the date range. A `SolarEclipse` contains the date and time of the eclipse, the eclipse type, its magnitude, and the gamma (γ) value. Gamma can be positive or negative representing whether the axis of the shadow falls north or south of the equator, respectively.

There are four eclipse types: *total*, *annular*, *partial*, and *hybrid*. See my [detailed blog post on solar eclipses](https://squarewidget.com/calculate-future-solar-eclipses/) for a description of eclipse events and these four types. 

Consult the sample console app entitled **3-SolarEclipses** on [GitHub](https://github.com/jamesstill/Astronomy) for an example that exercises the calculator. 

```
DateOnly startDate = new(1785, 1, 1);
DateOnly endDate = new(1785, 12, 31);
DateRange dateRange = new(startDate, endDate);

IEnumerable<SolarEclipse> eclipses = SolarEclipseCalculator.Calculate(dateRange);

foreach (var eclipse in eclipses)
{
    Console.WriteLine(eclipse.ToString());
}

/* Displays:

02-09-1785 12:41 UTC  magnitude:        g:  0.0086   Total
08-05-1785 01:38 UTC  magnitude:        g: -0.0825   Annular
*/
```

### Positions of the Galilean Moons of Jupiter Calculator
The `JupiterSatellitePositionCalculator` takes any `DateTime` and returns a `SatellitePositions` that describes the apparent rectangular coordinates of each of the four Galilean satellites for the date. Consult the sample console app entitled **4-JupiterSatellitePositions** on [GitHub](https://github.com/jamesstill/Astronomy) for an example that exercises the calculator.  In this code sample we are getting the satellite positions for the upcoming week. Note that the `SatellitePositions` class overrides the `ToString()` method and rounds off decimal points to two places for display purposes.

```
using SquareWidget.Astronomy.Core.Calculators;
using SquareWidget.Astronomy.Core.Models;

DateTime startDate = DateTime.Today;
DateTime endDate = startDate.AddDays(7);

for (var d = startDate; d <= endDate; d = d.AddDays(1))
{
    SatellitePositions positions = JupiterSatellitePositionCalculator.Calculate(d);
    Console.WriteLine(positions.ToString());
}

/* Displays:

2/14/2024 12:01 AM
      Io - X:  -1.07   Y:  -0.30
  Europa - X:  -8.87   Y:   0.16
Ganymede - X:  13.76   Y:   0.30
Callisto - X:   4.22   Y:   1.33

2/15/2024 12:01 AM
      Io - X:  -1.36   Y:   0.29
  Europa - X:  -1.04   Y:  -0.48
Ganymede - X:   4.27   Y:   0.74
Callisto - X:  -5.64   Y:   1.32

2/16/2024 12:01 AM
      Io - X:   3.48   Y:  -0.25
  Europa - X:   9.40   Y:   0.05
Ganymede - X:  -8.30   Y:   0.64
Callisto - X: -14.71   Y:   1.12

2/17/2024 12:01 AM
      Io - X:  -5.12   Y:   0.15
  Europa - X:  -2.44   Y:   0.47
Ganymede - X: -14.92   Y:   0.09
Callisto - X: -21.73   Y:   0.77

2/18/2024 12:01 AM
      Io - X:   5.85   Y:  -0.04
  Europa - X:  -8.36   Y:  -0.21
Ganymede - X: -10.85   Y:  -0.53
Callisto - X: -25.74   Y:   0.31

2/19/2024 12:01 AM
      Io - X:  -5.67   Y:  -0.09
  Europa - X:   5.91   Y:  -0.37
Ganymede - X:   0.99   Y:  -0.77
Callisto - X: -26.21   Y:  -0.19

2/20/2024 12:01 AM
      Io - X:   4.54   Y:   0.19
  Europa - X:   6.16   Y:   0.37
Ganymede - X:  12.12   Y:  -0.45
Callisto - X: -23.12   Y:  -0.67

2/21/2024 12:01 AM
      Io - X:  -2.69   Y:  -0.27
  Europa - X:  -8.09   Y:   0.24
Ganymede - X:  14.50   Y:   0.19
Callisto - X: -16.89   Y:  -1.05
*/
```

### Sources
Algorithms are implemented from many sources including formulas published on Wikipedia, NASA (DeltaT), the U.S. Naval Observatory, and from Jean Meeus *Astronomical Algorithms*, 2nd Edition. Additionally, I benefited from consulting W. M. Smart (*Textbook on Spherical Astronomy*, 6th Edition) and J. L. Lawrence (*Celestial Calculations*). Heliocentric spherical coordinates for all planets are from the [VSOP87 Theory Series D](https://phpsciencelabs.com/vsop87-source-code-generator-tool/) data. Last, the library uses nutations in longitude, obliquity, and the obliquity of the ecliptic from the [IAU SOFA](https://iausofa.org/) ANSI C code base.

### Contributing
I welcome community pull requests for bug fixes, enhancements, and documentation. Please repro the issue if it's a bug and provide unit tests accordingly. 