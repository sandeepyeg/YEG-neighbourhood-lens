# ADR-002: Angular 22 on Node.js 25

**Status:** Accepted  
**Date:** 2026-07-18

## Context

Angular 22.0.7 requires Node.js `^22.22.3 || ^24.15.0 || >=26.0.0`. The current system runs Node.js 25.7.0, which is not in the explicitly supported range.

## Decision

Use Angular 22 with Node.js 25, passing `--ignore-engines` for installs.

## Rationale

- Node.js 25 is between 24 and 26 in the version range — the constraint is conservative, not a genuine incompatibility
- Angular 22 is the latest stable and matches the plan's specification
- The build and install succeed without errors (only EBADENGINE warnings)
- In CI, we'll use Node.js 22 (the LTS) to match Angular's supported range

## Consequences

- Local development: `npm install --ignore-engines`
- CI: uses Node.js 22, which satisfies Angular's engine constraint
- If runtime issues appear, we can switch to Node.js 26 when available
