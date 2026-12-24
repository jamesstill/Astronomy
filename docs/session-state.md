# Session State

## Active Focus
- **Target:** Implemented rise, transit, and set calculations for issue #52.
- **Relevant Files / Refs:**
  - `https://github.com/jamesstill/Astronomy/issues/52`
  - `src/SquareWidget.Astronomy.Core/RiseTransitSetCalculator.cs`
  - `src/SquareWidget.Astronomy.Core/RiseTransitSetTimes.cs`
  - `src/SquareWidget.Astronomy.Core/UnitsOfMeasure/Moment.cs`
  - `src/SquareWidget.Astronomy.Core/CelestialObjects/CelestialBody.cs`
  - `test/SquareWidget.Astronomy.Core.Tests/RiseTransitSetCalculatorTests.cs`

## Settled in This Thread
- Implemented `RiseTransitSetCalculator` and `RiseTransitSetTimes`.
- Added composition-based sampling of `CelestialBody` at UTC candidate moments.
- Sun horizon is -0.8333 degrees; planet horizon is -0.5667 degrees; Moon horizon is `0.7275 * horizontalParallax - 0.5667`.
- Callers may override the horizon with `Degrees? horizonAltitude`.
- Transit is a local-hour-angle-zero crossing; rise/set use horizon altitude crossings.
- Windows are half-open `[start, end)` and the single-start overload defaults to 24 hours.
- Circumpolar or absent events return `null` for that event while preserving meridian transits.
- Latitude, longitude, horizon, moment, and window inputs are validated.
- Added focused tests for Sun, Moon, Mars, longitude shifts, horizon overrides, boundaries, and invalid inputs.

## Open Questions
- None.

## Next Step
- Wait for the next issue or design target.