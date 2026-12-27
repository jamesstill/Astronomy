# Decisions

<!-- Record settled choices incrementally as they are agreed upon. Keep each entry focused on context, decision, and trade-offs. -->

## ADR-0001: Compose CelestialBody Around Existing Body Types
- **Status:** Accepted
- **Context:** Issue #67 requires a common wrapper for downstream code without changing the existing `Sun`, `Moon`, `Planet`, or `PlanetFactory` APIs.
- **Decision:** Add a sealed `CelestialBody` in `SquareWidget.Astronomy.Core.CelestialObjects`. Store a `Moment` and exactly one of `Sun?`, `Moon?`, or `Planet?`, constructed only through private-constructor static factories `FromSun`, `FromMoon`, and `FromPlanet`. `FromPlanet` delegates to `PlanetFactory.Create`.
- **Alternatives Considered:** A shared inheritance hierarchy was rejected because it would couple unrelated existing body models and force constructor/member changes. A separate planet factory was rejected because `PlanetFactory` already owns planet-name mapping. A body-kind enum was deferred because the populated reference is sufficient for initial callers.
- **Consequences:** Existing types remain unchanged. `CelestialBody` contains only composition and does not add convenience calculations. Callers must branch by non-null composed reference. Invalid planet names preserve `PlanetFactory.Create` semantics. Horizon conventions remain deferred to issue #52.

## ADR-0002: Stateless Rise, Transit, and Set Calculation
- **Status:** Accepted
- **Context:** Issue #52 requires rise, transit, and set events for Sun, Moon, and planet bodies across UTC windows, with different apparent-horizon conventions and circumpolar behavior.
- **Decision:** Implement `RiseTransitSetCalculator` and `RiseTransitSetTimes` in the core namespace. Use 10-minute candidate sampling, iterative bisection with a one-second tolerance and 40-iteration cap, existing `SiderealTime`/coordinate code, and body-specific candidates through `CelestialBody`. Use half-open UTC windows and null event fields for absent crossings.
- **Alternatives Considered:** A single shared inheritance hierarchy was rejected. Closed or start-only windows were rejected in favor of the issue's half-open `[start, end)` contract. Closed-form-only event solving was rejected because Moon and planet coordinates vary appreciably over the window.
- **Consequences:** The calculator is pure and stateless. It adds no runtime dependency and adds no mutable coordinate state. Reference accuracy depends on the existing body models and the 10-minute seed plus iterative refinement.