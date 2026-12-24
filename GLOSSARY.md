# Glossary

Definitions describe the meaning used by `SquareWidget.Astronomy.Core`.

## Core Domain Terms

- **Celestial object:** A Sun, Moon, planet, or planetary satellite modeled by the library.
- **CelestialBody:** A composition wrapper that associates one `Moment` with exactly one underlying `Sun`, `Moon`, or `Planet` reference. It is a common downstream-facing value and does not replace or add inheritance to those existing types.
- **Sun:** A `CelestialObjects.Stars.Sun` instance initialized with a `Moment`. Its properties derive apparent solar position and related mean, true, and distance values.
- **Moon:** A `CelestialObjects.Moons.Moon` instance initialized with a `Moment`. It exposes geocentric/apparent ecliptical and equatorial coordinates, distance, horizontal parallax, nutation, and lunar periodic-series properties.
- **Planet:** A base `CelestialObjects.Planets.Planet` type holding a `Moment`, mean orbital elements, and spherical heliocentric coordinates.
- **Planet subclass:** A concrete planet such as `Mercury`, `Venus`, `Earth`, `Mars`, `Jupiter`, `Saturn`, `Uranus`, or `Neptune`.
- **PlanetFactory:** The existing creator that maps a `PlanetName` constant to a concrete `Planet` subclass for a `Moment`.
- **MoonPhase:** A named lunar phase associated with a `Moment`.
- **PlanetName:** A stable string constant for a supported planet: Mercury, Venus, Earth, Mars, Jupiter, Saturn, Uranus, or Neptune.
- **PhaseName:** A stable string constant for New Moon, First Quarter, Full Moon, or Last Quarter.
- **Satellite:** A Jupiter satellite or other body represented by name and apparent rectangular coordinates `X` and `Y` in the plane perpendicular to the observer-to-planet line of sight.
- **SatellitePositions:** A date with the corresponding collection of `Satellite` positions.
- **SeasonalEvent:** An equinox or solstice milestone paired with an estimated UTC `Moment`.
- **RiseTransitSetTimes:** The three nullable UTC event moments returned for one celestial body and observer window. A non-occurring or circumpolar event is `null`.
- **Meridian transit:** The moment at which a body has local hour angle `H = 0`; it does not depend on the rise/set horizon altitude.
- **Rise/Set horizon crossing:** A crossing of the configured apparent horizon altitude, conventionally -0.8333 degrees for the Sun, -0.5667 degrees for planets, and a lunar parallax formula for the Moon.
- **Half-open event window:** The UTC interval `[start, end)`, in which `start` is included and `end` is excluded.
- **Apside:** A point of greatest or least separation between an orbiting body and its primary. Perigee/apogee apply to the Moon; perihelion/aphelion apply to planets.
- **Eclipse magnitude:** The fraction of a solar or lunar diameter covered at greatest eclipse for the eclipse model in use.
- **Solar eclipse gamma:** The least distance from the Moon's shadow axis to Earth's center, expressed in Earth equatorial radii. Negative and positive values indicate opposite sides of the central axis.
- **Lunar eclipse:** A penumbral, partial, or total eclipse classified by the Earth's shadow relationship to the Moon.
- **Solar eclipse:** A partial, total, annular, or hybrid eclipse; `Unknown` is an allowed fallback value in the model.

## Time and Epochs

- **Moment:** A specific calendar point represented by UTC-oriented proleptic Gregorian components down to optional milliseconds, using astronomical year numbering. It is the shared time input for calculations and celestial objects.
- **JDE:** Julian Day Ephemeris, the library's Julian-day representation used for astronomical calculations.
- **JD:** Julian Date. Public `Moment` behavior is expressed as JDE/Julian-day values even though some variable names and examples may use JD or Julian Day.
- **MJD:** Modified Julian Date, computed as JDE minus 2400000.5.
- **Day D:** The number of days from J2000.0, computed as JDE minus 2451545.0.
- **Century T:** Julian centuries from J2000.0, computed as (JDE minus 2451545.0) divided by 36525.
- **J2000.0:** The standard epoch at 2451545.0 JDE; `Moment.GetJ2000Moment()` returns 2000-01-01 12:00 TT.
- **UT1/UTC assumption:** Library constructors and examples treat the supplied calendar time as Universal Time. `Moment.ToTerrestrialTime()` adds the year-based `DeltaT` approximation and treats UTC as UT1 for moderate-accuracy calculations.
- **Terrestrial Time (TT):** A dynamical time scale used for orbital and lunar ephemerides. Convert a UT1/UTC-oriented `Moment` with `ToTerrestrialTime()` before models that explicitly require TT.
- **Delta T:** TT minus UT1, estimated in this library from a year-based table through `DeltaT.GetValue(year)`. It is not suitable for precision time-scale work.
- **Sidereal time:** Rotation angle of Earth relative to a celestial reference. The library provides Greenwich/local mean and apparent values.

## Coordinate Systems and Components

- **Geocentric position:** A position measured with Earth as the origin.
- **Topocentric position:** A position measured from a specified observer location on or above Earth's surface rather than Earth's center.
- **Apparent position:** A position corrected for effects such as nutation, aberration, atmospheric refraction, or the local observing geometry as specified by the calculator.
- **Equatorial coordinates:** Right ascension (alpha), declination (delta), and obliquity (epsilon). Right ascension is angular clock-like position; declination is angular position north or south of the celestial equator.
- **Ecliptical coordinates:** Ecliptic longitude (lambda), ecliptic latitude (beta), and obliquity (epsilon), measured relative to the mean plane of Earth's orbit and associated equinox.
- **Horizontal coordinates:** Altitude `h` and azimuth `A` for a specific observer location and moment. Altitude is measured above the horizon; azimuth conventions and range follow the library implementation.
- **Galactic coordinates:** Galactic longitude and latitude in a galactic reference frame.
- **Longitude convention:** Observer longitude `L` is east-positive. Enter west longitude as a negative sexagesimal angle.
- **Latitude convention:** Observer latitude (phi) follows the usual positive-north/negative-south sign convention.
- **Hour angle:** Local sidereal time minus apparent right ascension. It describes an object's angular offset west/east of the local meridian.
- **Bright limb:** The illuminated limb of the Moon or a planet. The bright-limb position angle is measured under the convention used by `BrightLimbCalculator`.
- **Spherical LBR coordinates:** Heliocentric longitude `L`, latitude `B`, and radius-vector distance `R` representation used internally for planets.
- **OrbitalElements:** The set of mean orbital elements for a planet at a moment, supplied through the library's planet-specific builders.
- **Radius vector:** The instantaneous distance of a body from the Sun or Earth according to the specific astronomical formula, represented as an `AstronomicalUnits` value where applicable.

## Angle and Distance Units

- **Degrees:** A decimal-degree wrapper with conversion to radians and reduction into an angular range.
- **Radians:** A radian wrapper with conversion to degrees and reduction by the library's angle helpers.
- **SexagesimalAngle:** Degrees, arcminutes, and arcseconds, represented with sign rules for negative DMS values.
- **RightAscension:** Hours, minutes, and seconds. One hour is 15 degrees.
- **Astronomical unit (AU):** Approximately the mean Sun-Earth distance. One AU is defined in the library as 149597870700 meters and converts to 149597870.700 kilometers.
- **Kilometer distance:** Geocentric Moon distance and Earth-Moon geometry represented in kilometers.
- **LightTime:** Light-travel duration, where one AU corresponds to 499.004786385 seconds.
- **Horizontal parallax:** The angular difference between geocentric and topocentric directions caused by observer displacement. The Moon stores this as a `Degrees` value derived from geocentric distance.

## Corrections and Transformations

- **AtmosphericRefraction:** A deterministic Bennett-model correction that increases apparent altitude. The supported observed-altitude range is -1 degree through 90 degrees; pressure is in hPa and temperature is in Celsius.
- **Precession:** A transformation that changes coordinates between J2000.0 and the date of a target `Moment`.
- **Nutation:** A short-period correction to longitude (Delta Psi), obliquity (Delta epsilon), and true obliquity (epsilon) for the ecliptic.
- **Obliquity of the ecliptic:** The angle between the ecliptic and equatorial planes, exposed as mean or true obliquity where the specific calculation distinguishes them.
- **Aberration:** A correction that accounts for observer motion and the finite speed of light. Solar position code applies the relevant apparent-position correction.
- **CoordinateConverter:** A conversion utility for supported coordinate systems, especially ecliptical/equatorial/galactic transformations.
- **TopocentricConverter:** A coordinate conversion utility for moving geocentric equatorial coordinates to a specific observer location.
- **PrecessionConverter:** A coordinate transformation utility for J2000.0 and date-of-date precession.

## Calculators and Results

- **GeocentricPosition:** A model containing geocentric celestial coordinates and their associated values.
- **GeocentricPositionCalculator:** Calculates a body's geocentric position for a `Moment`.
- **EquinoxSolsticeCalculator:** Estimates equinox and solstice `SeasonalEvent` moments.
- **MoonPhaseDatesCalculator:** Finds New Moon, First Quarter, Full Moon, and Last Quarter moments.
- **LunarApsidesCalculator:** Finds lunar perigee/apogee passages and their moments.
- **PlanetaryApsidesCalculator:** Finds planetary perihelion/aphelion passages and their moments.
- **LunarEclipseCalculator:** Calculates lunar eclipse circumstances and classifications.
- **SolarEclipseCalculator:** Calculates solar eclipse circumstances, magnitude, gamma, and type for a date range.
- **JupiterSatellitePositionCalculator:** Calculates apparent rectangular positions of Jupiter's Galilean satellites.
- **SaturnRingPositionAngleCalculator:** Calculates Saturn ring-system orientation quantities for a `Moment`.
- **SolarSystemTriangleCalculator:** Calculates angles within a Sun-Earth-planet geometric triangle.
- **SundialCalculator:** Calculates sundial-related angles for an observer and moment.
- **LightTimeCalculator:** Applies light-travel-time geometry or estimates based on distance and light-time conventions.
- **DateRange:** A start/end pair delimiting the interval for a series or search calculation.

## Repository Conventions

- **UTC calendar input:** A `Moment` constructor stores UTC-oriented calendar fields unless the caller supplies a valid UT1/TT context explicitly for a model that converts time scales.
- **East-positive longitude:** All observer longitudes and sidereal-hour-angle calculations use east-positive input conventions.
- **Stateless transform:** Converters and calculators return new values and do not maintain observer or coordinate state.
- **Third-party dependencies:** The core project declares ASCOM.Tools and ASCOM.AstrometryTools package references; the test project also uses its test framework packages. The repository does not introduce a separate astronomy or coordinate-calculation dependency beyond these declared packages.

## Out of Scope / Non-Definitions

- **Celestial sphere:** Used informally in documentation only; it is not an exposed library type.
- **Apparent altitude:** Atmospheric-refraction output increases geometric altitude to apparent altitude, but the library does not add a full atmospheric or instrument-correction pipeline.
- **Precision UTC/TT conversion:** `ToTerrestrialTime()` is an approximate, year-based `DeltaT` conversion and is not intended as a complete UT1/UTC/TT metrology implementation.