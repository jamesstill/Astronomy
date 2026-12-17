# Session State

## Active Focus
- **Target:** Design `CelestialBody` for issue #67 as a prerequisite to issue #52.
- **Relevant Files / Refs:**
  - `https://github.com/jamesstill/Astronomy/issues/67`
  - `src/SquareWidget.Astronomy.Core/CelestialObjects/`
  - `src/SquareWidget.Astronomy.Core/UnitsOfMeasure/Moment.cs`
  - `src/SquareWidget.Astronomy.Core/CelestialObjects/CelestialBody.cs`
  - `test/SquareWidget.Astronomy.Core.Tests/CelestialBodyTests.cs`
  - `src/SquareWidget.Astronomy.Core/Globals.cs`

## Settled in This Thread
- Implemented the composition-only `CelestialBody` for issue #67.
- Added `CelestialBodyTests` covering Sun, Moon, Earth, and invalid planet-name delegation.
- Use composition around `Moment`; do not create an inheritance hierarchy for `Sun`, `Moon`, and `Planet`.
- Preserve existing body constructors and public members.
- `CelestialBody.FromPlanet` will reuse `PlanetFactory.Create` as the sole planet-name mapping.
- The library remains stateless and dependency-free for this design.
- `CelestialBody` will live in `SquareWidget.Astronomy.Core.CelestialObjects`.
- The selected body will be identified by the one non-null `Sun`, `Moon`, or `Planet` property; no body-kind enum or subtype is needed for this prerequisite.
- The private constructor plus static factories will enforce exactly one underlying body.
- Invalid planet names remain `PlanetFactory.Create`'s responsibility and exception contract.
- Horizon altitude conventions are explicitly out of scope for issue #67 and should be designed in issue #52.

## Open Questions
- None.

## Next Step
- Wait for the next issue or design target.