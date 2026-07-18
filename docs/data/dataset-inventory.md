# Dataset Inventory

**Generated:** 2026-07-18T00:00:00Z  
**Status:** Phase 0 — Metadata validated, sample data confirmed

## Overview

All 14 datasets from the plan have been validated against the Edmonton Socrata Open Data API. Metadata (columns, types, row counts, last-updated) was retrieved from `https://data.edmonton.ca/api/views/{id}`. Sample rows were retrieved from `https://data.edmonton.ca/resource/{id}.json?$limit=2` where applicable.

---

## 1. Neighbourhoods

| Field | Value |
|-------|-------|
| **Dataset ID** | `65fr-66s6` |
| **Name** | City of Edmonton - Neighbourhoods |
| **Last Updated** | 2026-07-11 (row 1783930967) |
| **Geometry** | ✅ Included (`geometry_multipolygon`) |

**Columns:**

| Column | Type | Notes |
|--------|------|-------|
| `name` | text | Neighbourhood Name |
| `neighbourhood_number` | number | Unique identifier |
| `descriptive_name` | text | Display/friendly name |
| `description` | text | Historical/boundary context |
| `effective_start_date` | calendar_date | When neighbourhood was established |
| `effective_end_date` | calendar_date | If retired |
| `civic_ward_name` | text | Current ward |
| `district` | text | Planning District |
| `geometry_multipolygon` | multipolygon | Full boundary geometry |

**Sample:** Abbottsfield (2010), Albany (3460)

**Notes:**
- No `IsResidential` or `NeighbourhoodType` column — will need to infer from data or use supplemental logic
- Effective dates: most neighbourhoods have a start date but no end date
- This dataset includes BOTH geometry and metadata — preferred over `wps4-8auk`

---

## 2. Neighbourhood Geometry (Map View)

| Field | Value |
|-------|-------|
| **Dataset ID** | `wps4-8auk` |
| **Name** | City of Edmonton - Neighbourhoods (Map View) |
| **Last Updated** | 2026-07-11 |
| **Geometry** | ❌ GeoJSON returns `null` geometry |

**Decision:** This view does not provide usable GeoJSON. Use `65fr-66s6` geometry directly. Drop `wps4-8auk` as a geometry source.

---

## 3. Neighbourhood Boundaries (2019 Fallback)

| Field | Value |
|-------|-------|
| **Dataset ID** | `xu6q-xcmj` |
| **Name** | Neighbourhood Boundaries : 2019 |
| **Last Updated** | 2019-07-09 |
| **Geometry** | ✅ Valid MultiPolygon GeoJSON |

**Columns:**

| Column | Type | Notes |
|--------|------|-------|
| `neighbourh` | number | Neighbourhood Number (truncated name) |
| `descriptiv` | text | Friendly Name (truncated name) |
| `descriptio` | text | Description (truncated name) |
| `the_geom` | multipolygon | Boundary geometry |

**Notes:**
- 2019 boundaries — out of date, use only as emergency fallback
- If used, display "2019" as effective year
- Column names are truncated

---

## 4. Parks

| Field | Value |
|-------|-------|
| **Dataset ID** | `gdd9-eqv9` |
| **Name** | Parks |
| **Last Updated** | 2026-07-11 |

**Columns:**

| Column | Type | Notes |
|--------|------|-------|
| `id` | number | Park ID |
| `official_name` | text | May be null |
| `common_name` | text | Commonly used name |
| `status` | text | Active, etc. |
| `type` | text | Park, etc. |
| `class` | text | Natural Area Park, etc. |
| `address` | text | May be null |
| `area` | number | Area in m² |
| `longitude` | number | |
| `latitude` | number | |
| `geometry_multipolygon` | multipolygon | Park polygon |

**Sample:** Clover Bar Area Park 3 (id: 2998)

---

## 5. Playgrounds

| Field | Value |
|-------|-------|
| **Dataset ID** | `9nqb-w48x` |
| **Name** | Playgrounds |
| **Last Updated** | 2026-07-11 |

**Key Columns:**

| Column | Type | Notes |
|--------|------|-------|
| `id` | number | Playground ID |
| `name` | text | Playground name |
| `address` | text | Street address |
| `type` | text | e.g., "Playground" |
| `surface_type` | text | Sand, etc. |
| `accessibility` | text | Unknown, Accessible, Not Accessible |
| `user_category` | text | Junior, Junior/Senior, etc. |
| `maintainer` | text | Parks |
| `redevelopment_date` | calendar_date | |
| `latitude` / `longitude` | number | |
| `geometry_point` | point | ✅ Point geometry |
| `neighbourhood_id` | number | ✅ Pre-assigned |
| `neighbourhood_name` | text | ✅ Pre-assigned |

**Sample:** Belle Rive (2050), Mayliewan Park (2511)

**Accessibility field:** Values include "Unknown" — need to treat "Unknown" as non-accessible for stats.

---

## 6. 311 Requests

| Field | Value |
|-------|-------|
| **Dataset ID** | `q7ua-agfg` |
| **Name** | 311 Requests |
| **Last Updated** | 2026-07-18 |

**Key Columns:**

| Column | Type | Notes |
|--------|------|-------|
| `row_id` | text | Primary key |
| `date_closed` | calendar_date | |
| `date_created` | calendar_date | |
| `year` | number | |
| `month_number` | number | |
| `month` | text | Month name |
| `request_status` | text | |
| `status_detail` | text | |
| `service_category` | text | e.g., "Maintenance - Snow and Ice" |
| `service_description` | text | |
| `interaction_channel` | text | |
| `service_area` | text | |
| `referral_type` | text | |
| `neighbourhood_id` | number | ✅ Pre-assigned |
| `neighbourhood` | text | |
| `ward` | text | |
| `count` | number | Always "1" in sample rows |

**Sample:** Delwood - Snow Maintenance (2026-01), Allendale - Parking Complaints (2026-01)

**Notes:**
- Already aggregated with `count` field (always 1 in sample)
- NBHD coordinates are centroid-based, not exact request locations
- Use `neighbourhood_id` for joining; validate against official neighbourhood list

---

## 7. General Building Permits

| Field | Value |
|-------|-------|
| **Dataset ID** | `24uj-dj8v` |
| **Name** | General Building Permits |
| **Last Updated** | 2026-07-18 |

**Key Columns:**

| Column | Type | Notes |
|--------|------|-------|
| `row_id` | text | Primary key |
| `issue_date` / `permit_date` | calendar_date | |
| `year` | number | |
| `month_number` | number | |
| `job_category` | text | e.g., "Commercial Final" |
| `job_description` | text | |
| `building_type` | text | e.g., "Transportation Terminals (440)" |
| `work_type` | text | e.g., "(01) New" |
| `construction_value` | number | |
| `floor_area` | number | |
| `units_added` | number | Residential units created |
| `address` | text | ⚠️ Do not expose publicly |
| `neighbourhood_numberr` | text | Typo in source — "numberr" |
| `neighbourhood` | text | |
| `zoning` | text | |
| `latitude` / `longitude` | number | |
| `geometry_point` | point | ✅ Point geometry |
| `occupancy_granted_date` | text | May contain date string |

**Sample:** Davies LRT Station (2019), Central LRT Station (2022)

**Warning:** The `neighbourhood_numberr` field has a typo with double 'r'. This is the source's actual column name.

---

## 8. Development Permits

| Field | Value |
|-------|-------|
| **Dataset ID** | `2ccn-pwtu` |
| **Name** | Development Permits |
| **Last Updated** | 2026-07-18 |

**Key Columns:**

| Column | Type | Notes |
|--------|------|-------|
| `city_file_number` | text | Primary key |
| `permit_type` | text | Minor/Major Development Permit |
| `permit_class` | text | Permitted/Discretionary Development |
| `permit_date` | calendar_date | |
| `status` | text | Approved, etc. |
| `description_of_development` | text | |
| `address` | text | ⚠️ Do not expose publicly |
| `neighbourhood_id` | text | String, not number |
| `neighbourhood` | text | |
| `neighbourhood_classification` | text | Developing, Mature, etc. |
| `ward` | text | |
| `zoning` | text | |
| `land_parcel_count` | number | |
| `latitude` / `longitude` | number | |
| `geometry_point` | point | ✅ Point geometry |

**Sample:** Breckenridge Greens - Basement development (2016)

**Note:** `neighbourhood_id` is a text field, unlike other datasets where it's numeric.

---

## 9. Traffic Disruptions

| Field | Value |
|-------|-------|
| **Dataset ID** | `k4tx-5k8p` |
| **Name** | Traffic Disruptions |
| **Last Updated** | 2026-07-18 |

**Key Columns:**

| Column | Type | Notes |
|--------|------|-------|
| `disruption_id` | number | |
| `date_issued` | calendar_date | |
| `start_date` | calendar_date | |
| `finish_date` | calendar_date | May be null for ongoing |
| `status` | text | Complete, Active, etc. |
| `closure` | text | Full, Partial, etc. |
| `on_street` | text | |
| `from_street` / `to_street` | text | |
| `impact` | text | |
| `details` | text | Longer description |
| `description` | text | Short description (e.g., "UTILITY REPAIR") |
| `activity_type` | text | Construction, etc. |
| `traffic_district` | text | Central, etc. |
| `infrastructure` | text | Road, etc. |
| `point` | point | ✅ Point geometry |

**Sample:** Alex Taylor Road NW closure (Jan 2026), 108 St test disruption

**Note:** No `neighbourhood_id` directly — needs PostGIS spatial assignment.

---

## 10. Public Libraries

| Field | Value |
|-------|-------|
| **Dataset ID** | `jn25-zspi` |
| **Name** | Public Libraries |
| **Last Updated** | 2026-07-14 |

**Key Columns:**

| Column | Type | Notes |
|--------|------|-------|
| `branch_id` | text | e.g., "EPLABB" |
| `branch` | text | Branch name |
| `address` | text | |
| `postal_code` | text | |
| `phone_number` | text | |
| `free_wifi` | text | Yes/No |
| `{day}_open` / `{day}_close` | text | Operating hours |
| `latitude` / `longitude` | number | |
| `geometry_point` | point | ✅ Point geometry |

**Sample:** Abbottsfield - Penny McKee (EPLABB)

**Note:** No `neighbourhood_id` — needs spatial assignment. 21 EPL branches.

---

## 11. Transit Stops (ETS Bus Stops)

| Field | Value |
|-------|-------|
| **Dataset ID** | `bubb-yjc9` |
| **Name** | ETS Bus Stops |
| **Last Updated** | 2026-04-18 |

**Key Columns:**

| Column | Type | Notes |
|--------|------|-------|
| `stop_name` | text | |
| `stop_lat` | number | |
| `stop_lon` | number | |

**Sample:** 100A Street (53.5412, -113.492)

**Note:** Minimal schema — only name and coordinates. No geometry point field. No neighbourhood assignment. Needs PostGIS spatial join. Updated April 2026 (3 months behind as of July 2026).

---

## 12. Schools (EPSB)

| Field | Value |
|-------|-------|
| **Dataset ID** | `996c-239n` |
| **Name** | Edmonton Public School Board (EPSB) School Locations |
| **Last Updated** | 2026-04-20 |

**Key Columns:**

| Column | Type | Notes |
|--------|------|-------|
| `abed_id` | text | Alberta Education School ID |
| `epsb_id` | number | EPSB internal ID |
| `school_nam` | text | School Name (truncated name) |
| `sch_type` | text | JR (Junior High), etc. |
| `grades` | text | e.g., "Gr 7 to 9" |
| `sch_addres` | text | School Address |
| `sch_city` | text | |
| `sch_postal` | text | |
| `school_web` | text | Website URL |
| `school_ema` | text | Email |
| `school_pho` | text | Phone |
| `dc` | text | Specialized programming codes |
| `prg` | text | Programs |
| `latitude` / `longitude` | number | |
| `geometry_point` | point | ✅ Point geometry |

**Sample:** Steele Heights (EPSB ID: 532)

**Note:** No `neighbourhood_id` — needs spatial assignment. Column names truncated. EPSB-only (no separate Catholic school dataset in plan).

---

## 13. Property Assessments (Current Year)

| Field | Value |
|-------|-------|
| **Dataset ID** | `q7d6-ambg` |
| **Name** | Property Assessment Data (Current Calendar Year) |
| **Last Updated** | 2026-07-11 |

**Key Columns:**

| Column | Type | Notes |
|--------|------|-------|
| `account_number` | text | ⚠️ Must not expose publicly |
| `suite` | text | |
| `house_number` | text | ⚠️ Must not expose publicly |
| `street_name` | text | ⚠️ Must not expose publicly |
| `neighbourhood_id` | number | ✅ Present |
| `neighbourhood` | text | ✅ Present |
| `ward` | text | |
| `assessed_value` | text | String! May contain commas |
| `tax_class` | text | Residential, Non-Residential, etc. |
| `garage` | text | Y/N |
| `mill_class_1/2/3` | text | Assessment classes |
| `tax_class_pct_1/2/3` | text | Percentages |
| `latitude` / `longitude` | text | String! Not number |

**Sample:** 870 Abbottsfield Road NW, assessed at $165,000, Residential, no garage.

**Critical:**
- `assessed_value` is a text field (may contain commas/formatting) — parse to decimal
- `latitude`/`longitude` are text fields — parse to double
- Must aggregate by neighbourhood before public API
- Must strip account_number, house_number, street_name before any exposure
- No year_built field in current dataset — use historical dataset for year_built

---

## 14. Property Assessments (Historical)

| Field | Value |
|-------|-------|
| **Dataset ID** | `qi6a-xuwt` |
| **Name** | Property Assessment Data (Historical) |
| **Last Updated** | 2026-01-12 |

**Key Columns:**

| Column | Type | Notes |
|--------|------|-------|
| `account_number` | text | ⚠️ Must not expose publicly |
| `assessment_year` | number | ✅ Year of assessment |
| `suite` | text | |
| `house_number` | text | ⚠️ Must not expose publicly |
| `street_name` | text | ⚠️ Must not expose publicly |
| `legal_description` | text | ⚠️ Must not expose publicly |
| `latitude` / `longitude` | number | ✅ Numeric |
| `point_location` | point | ✅ Point geometry |
| `neighbourhood_name` | text | Text name, no ID |
| `year_built` | number | ✅ Present |
| `garage` | text | Y/N |
| `zoning` | text | |
| `lot_size` | number | |
| `assessed_value` | number | ✅ Numeric |
| `mill_class_1/2/3` | text | Assessment classes |
| `tax_class_pct_1/2/3` | text | Percentages |

**Sample:** 10821 150 Street NW, High Park, built 1955, assessed at $269,500 (2013).

**Critical:**
- `neighbourhood_name` is text only — must join via name matching to neighbourhood list
- Historical data includes `year_built` (not in current dataset)
- Assessment year explicitly tracked — use for trend analysis
- Must aggregate before public exposure

---

## Summary of Issues Found

| # | Issue | Datasets Affected | Resolution |
|---|-------|-------------------|------------|
| 1 | `wps4-8auk` GeoJSON returns null geometry | Geometry (Map View) | Use `65fr-66s6` geometry_multipolygon directly |
| 2 | `xu6q-xcmj` is 2019 geometry | Fallback geometry | Use only as emergency fallback; label year |
| 3 | `65fr-66s6` has no `IsResidential` column | Neighbourhoods | Must infer from data or supplemental source |
| 4 | `assessed_value` is text (may contain commas) | Current assessments | Parse to decimal |
| 5 | `latitude`/`longitude` are text in current assessments | Current assessments | Parse to double |
| 6 | No `year_built` in current assessments | Current assessments | Use historical dataset for year_built |
| 7 | `neighbourhood_numberr` typo in building permits | Building permits | Handle column name exactly as-is |
| 8 | `neighbourhood_id` is text in development permits | Development permits | Can't use integer FK; match via name or text |
| 9 | Historical assessments: `neighbourhood_name` only (no ID) | Historical assessments | Join via name matching |
| 10 | Traffic disruptions, libraries, transit stops, schools have no `neighbourhood_id` | Multiple | PostGIS spatial assignment required |
| 11 | Transit stops: no `geometry_point`, only lat/lon numbers | Transit stops | Build point geometry during import |
| 12 | Transit stops last updated April 2026 (3 months ago) | Transit stops | Note staleness; consider GTFS alternative (`4vt2-8zrq`) |
| 13 | EPSB-only schools in plan; no Catholic school dataset | Schools | Acceptable for MVP; note limitation |
| 14 | `accessibility` field on playgrounds is often "Unknown" | Playgrounds | Treat "Unknown" as null for accessible counts |

---

## Data Freshness (as of July 18, 2026)

| Dataset | Source Updated | Age |
|---------|---------------|-----|
| 311 Requests | Jul 18, 2026 | Same day |
| Building Permits | Jul 18, 2026 | Same day |
| Development Permits | Jul 18, 2026 | Same day |
| Traffic Disruptions | Jul 18, 2026 | Same day |
| Libraries | Jul 14, 2026 | 4 days |
| Playgrounds | Jul 11, 2026 | 7 days |
| Parks | Jul 11, 2026 | 7 days |
| Neighbourhoods | Jul 11, 2026 | 7 days |
| Current Assessments | Jul 11, 2026 | 7 days |
| Schools | Apr 20, 2026 | ~3 months |
| Transit Stops | Apr 18, 2026 | ~3 months |
| Historical Assessments | Jan 12, 2026 | ~6 months |
| 2019 Geometry (fallback) | Jul 2019 | ~7 years |
