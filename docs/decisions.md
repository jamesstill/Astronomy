# Decisions

<!-- Record settled choices incrementally as they are agreed upon. Keep each entry focused on context, decision, and trade-offs. -->

## ADR-0001: Compose CelestialBody Around Existing Body Types
- **Status:** Accepted
- **Context:** Issue #67 requires a common wrapper for downstream code without changing the existing `Sun`, `Moon`, `Planet`, or `PlanetFactory` APIs.
- **Decision:** Add a sealed `CelestialBody` in `SquareWidget.Astronomy.Core.CelestialObjects`. Store a `Moment` and exactly one of `Sun?`, `Moon?`, or `Planet?`, constructed only through private-constructor static factories `FromSun`, `FromMoon`, and `FromPlanet`. `FromPlanet` delegates to `PlanetFactory.Create`.
- **Alternatives Considered:** A shared inheritance hierarchy was rejected because it would couple unrelated existing body models and force constructor/member changes. A separate planet factory was rejected because `PlanetFactory` already owns planet-name mapping. A body-kind enum was deferred because the populated reference is sufficient for initial callers.
- **Consequences:** Existing types remain unchanged. `CelestialBody` contains only composition and does not add convenience calculations. Callers must branch by non-null composed reference. Invalid planet names preserve `PlanetFactory.Create` semantics. Horizon conventions remain deferred to issue #52.