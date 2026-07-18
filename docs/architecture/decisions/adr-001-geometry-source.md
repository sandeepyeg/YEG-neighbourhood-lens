# ADR-001: Use 65fr-66s6 Neighbourhood Dataset for Geometry

**Status:** Accepted  
**Date:** 2026-07-18

## Context

The plan specified `wps4-8auk` (Map View) as the preferred neighbourhood geometry source, with `xu6q-xcmj` (2019 boundaries) as fallback.

## Decision

Use `65fr-66s6` (City of Edmonton - Neighbourhoods) directly.

## Rationale

- `wps4-8auk` GeoJSON returns `null` geometry for all features — the map view does not expose geometry through the Socrata GeoJSON endpoint
- `65fr-66s6` contains the same metadata AND a valid `geometry_multipolygon` field with current (July 2026) boundaries
- `xu6q-xcmj` works but uses 2019 boundaries — only to be used as emergency fallback
- Using `65fr-66s6` avoids an extra dataset dependency

## Consequences

- One fewer Socrata dataset to maintain
- Geometry lives on the same record as neighbourhood metadata — no join required
- If the City splits geometry into a separate dataset in the future, we'll need to re-evaluate
- `xu6q-xcmj` is retained in the registry as an emergency fallback with a 7-year effective date caveat
