#!/usr/bin/env python3
"""Check that City of Edmonton Socrata dataset metadata is reachable and well-formed.

This is a metadata availability and schema-reporting check. It verifies that each
dataset's metadata endpoint returns HTTP 2xx, valid JSON and the required metadata
fields (id, name and columns with field names and types). It prints the current
schema for review but does not compare columns or types against the importers'
contract, so it is not schema-drift detection.
"""

from __future__ import annotations

import argparse
import http.client
import json
import sys
import urllib.error
import urllib.request
from dataclasses import dataclass
from datetime import datetime, timezone
from typing import Callable, Sequence

DEFAULT_DATASETS: tuple[str, ...] = (
    "65fr-66s6",
    "gdd9-eqv9",
    "9nqb-w48x",
    "q7ua-agfg",
    "24uj-dj8v",
    "2ccn-pwtu",
    "k4tx-5k8p",
    "jn25-zspi",
    "bubb-yjc9",
    "996c-239n",
    "q7d6-ambg",
    "qi6a-xuwt",
    "b7xu-k2x2",
)
DEFAULT_TIMEOUT_SECONDS = 20.0
MAX_RESPONSE_BYTES = 5 * 1024 * 1024

Fetch = Callable[[str, float], bytes]


class MetadataError(Exception):
    """A metadata request failed before a JSON payload could be evaluated."""


@dataclass(frozen=True)
class DatasetReport:
    dataset_id: str
    columns: tuple[tuple[str, str], ...] = ()
    updated_at: str = "unknown"
    error: str | None = None

    @property
    def ok(self) -> bool:
        return self.error is None


def fetch_metadata(dataset_id: str, timeout: float) -> bytes:
    url = f"https://data.edmonton.ca/api/views/{dataset_id}"
    request = urllib.request.Request(
        url,
        headers={
            "Accept": "application/json",
            "User-Agent": "yeglens-metadata-check/1.0",
        },
    )
    try:
        with urllib.request.urlopen(request, timeout=timeout) as response:
            status = getattr(response, "status", 200)
            if not 200 <= status < 300:
                raise MetadataError(f"HTTP {status}")
            body = response.read(MAX_RESPONSE_BYTES + 1)
    except MetadataError:
        raise
    except urllib.error.HTTPError as exc:
        raise MetadataError(f"HTTP {exc.code}") from exc
    except urllib.error.URLError as exc:
        reason = exc.reason
        if isinstance(reason, TimeoutError) or "timed out" in str(reason).lower():
            raise MetadataError(f"timeout after {timeout:g}s") from exc
        raise MetadataError(f"network error: {reason}") from exc
    except TimeoutError as exc:
        raise MetadataError(f"timeout after {timeout:g}s") from exc
    except (OSError, http.client.HTTPException) as exc:
        raise MetadataError(f"request failed: {exc}") from exc
    if len(body) > MAX_RESPONSE_BYTES:
        raise MetadataError(f"response exceeds {MAX_RESPONSE_BYTES} bytes")
    return body


def evaluate_metadata(dataset_id: str, body: bytes) -> DatasetReport:
    try:
        payload = json.loads(body.decode("utf-8"))
    except (UnicodeDecodeError, json.JSONDecodeError) as exc:
        return DatasetReport(dataset_id, error=f"malformed JSON: {exc}")
    if not isinstance(payload, dict):
        return DatasetReport(dataset_id, error="malformed metadata: expected a JSON object")
    if payload.get("id") != dataset_id:
        return DatasetReport(
            dataset_id,
            error=(
                "metadata id missing or does not match requested dataset "
                f"(got {payload.get('id')!r})"
            ),
        )
    name = payload.get("name")
    if not isinstance(name, str) or not name.strip():
        return DatasetReport(dataset_id, error="missing required metadata: name")
    columns = payload.get("columns")
    if not isinstance(columns, list) or not columns:
        return DatasetReport(dataset_id, error="missing required metadata: columns")
    parsed: list[tuple[str, str]] = []
    for index, column in enumerate(columns):
        if not isinstance(column, dict):
            return DatasetReport(dataset_id, error=f"malformed column at index {index}")
        field_name = column.get("fieldName")
        data_type = column.get("dataTypeName")
        if not isinstance(field_name, str) or not field_name.strip():
            return DatasetReport(dataset_id, error=f"column at index {index} missing fieldName")
        if not isinstance(data_type, str) or not data_type.strip():
            return DatasetReport(dataset_id, error=f"column {field_name!r} missing dataTypeName")
        parsed.append((field_name, data_type))
    updated = payload.get("rowsUpdatedAt")
    updated_at = "unknown"
    if isinstance(updated, (int, float)) and not isinstance(updated, bool):
        try:
            updated_at = datetime.fromtimestamp(updated, tz=timezone.utc).strftime(
                "%Y-%m-%dT%H:%M:%SZ"
            )
        except (OverflowError, OSError, ValueError):
            updated_at = "unknown"
    elif isinstance(updated, str) and updated.strip():
        updated_at = updated.strip()
    return DatasetReport(dataset_id, columns=tuple(parsed), updated_at=updated_at)


def check_dataset(dataset_id: str, fetch: Fetch, timeout: float) -> DatasetReport:
    try:
        body = fetch(dataset_id, timeout)
    except MetadataError as exc:
        return DatasetReport(dataset_id, error=str(exc))
    return evaluate_metadata(dataset_id, body)


def run_checks(
    dataset_ids: Sequence[str], fetch: Fetch, timeout: float
) -> list[DatasetReport]:
    return [check_dataset(dataset_id, fetch, timeout) for dataset_id in dataset_ids]


def main(argv: Sequence[str] | None = None, fetch: Fetch | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--timeout",
        type=float,
        default=DEFAULT_TIMEOUT_SECONDS,
        help=f"per-request timeout in seconds (default: {DEFAULT_TIMEOUT_SECONDS:g})",
    )
    parser.add_argument(
        "--datasets",
        nargs="+",
        default=list(DEFAULT_DATASETS),
        metavar="DATASET_ID",
        help="Socrata dataset ids to check (default: the 13 configured datasets)",
    )
    args = parser.parse_args(argv)
    if args.timeout <= 0:
        parser.error("--timeout must be greater than zero")

    reports = run_checks(args.datasets, fetch or fetch_metadata, args.timeout)
    failed = [report for report in reports if not report.ok]

    for report in reports:
        print(f"=== {report.dataset_id} ===")
        if report.ok:
            print(f"  OK: {len(report.columns)} columns; last updated: {report.updated_at}")
            schema = ", ".join(f"{name}:{data_type}" for name, data_type in report.columns)
            print(f"  Schema: {schema}")
        else:
            print(f"  FAILED: {report.error}")
    print()
    if failed:
        print(
            f"Summary: {len(reports) - len(failed)}/{len(reports)} datasets OK; "
            f"{len(failed)} failed."
        )
        for report in failed:
            print(f"  - {report.dataset_id}: {report.error}")
        return 1
    print(
        f"Summary: all {len(reports)} datasets returned valid metadata "
        "(availability and schema report only; no contract comparison)."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
