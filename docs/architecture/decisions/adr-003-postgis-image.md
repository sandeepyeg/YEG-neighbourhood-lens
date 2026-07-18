# ADR-003: pgvector/pgvector:pg16 for PostgreSQL + PostGIS

**Status:** Accepted  
**Date:** 2026-07-18

## Context

The plan requires PostgreSQL 16 with PostGIS. We need a Docker image that provides both.

## Decision

Use `pgvector/pgvector:pg16`.

## Rationale

- Official PostGIS images (`postgis/postgis:16-3.4`) are larger and sometimes lag behind PostgreSQL patch releases
- `pgvector/pgvector:pg16` bundles pgvector + PostGIS extensions in a single image
- This is an ARM64-compatible image, matching Oracle Ampere deployment
- If we later need vector search for enhanced search capabilities, pgvector is already available

## Consequences

- PostGIS functions must be enabled explicitly: `CREATE EXTENSION IF NOT EXISTS postgis;`
- Dockerfile will need to verify PostGIS availability in health checks
- Alternative: `postgis/postgis:16-3.4` if pgvector image causes issues
