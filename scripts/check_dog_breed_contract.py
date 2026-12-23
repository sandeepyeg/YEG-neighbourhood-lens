#!/usr/bin/env python3
"""Focused live contract check for the Dog Breed Count dataset (b7xu-k2x2).

Separate from the generic metadata availability reporter: this verifies the
columns/types the DogBreedImporter relies on and that a small sample of current
rows parses as non-negative integral counts. It is not a general schema-drift
checker for other importers.
"""

from __future__ import annotations

import argparse
import json
import sys
import urllib.error
import urllib.request
from dataclasses import dataclass
from decimal import Decimal, InvalidOperation
from typing import Callable, Sequence

DATASET_ID = "b7xu-k2x2"
METADATA_URL = f"https://data.edmonton.ca/api/views/{DATASET_ID}"
ROWS_URL = f"https://data.edmonton.ca/resource/{DATASET_ID}.json?$limit={25}"
REQUIRED_COLUMNS: tuple[tuple[str, str], ...] = (
    ("breed", "text"),
    ("count_o_objectid", "number"),
)
DEFAULT_TIMEOUT_SECONDS = 20.0
MAX_RESPONSE_BYTES = 5 * 1024 * 1024
MAX_INT = 2_147_483_647

Fetch = Callable[[str, float], bytes]


class ContractError(Exception):
    """A request or contract requirement failed."""


@dataclass(frozen=True)
class ContractReport:
    ok: bool
    sample_rows: int = 0
    error: str | None = None


def fetch_bytes(url: str, timeout: float) -> bytes:
    request = urllib.request.Request(
        url,
        headers={"Accept": "application/json", "User-Agent": "yeglens-dog-breed-contract/1.0"},
    )
    try:
        with urllib.request.urlopen(request, timeout=timeout) as response:
            body = response.read(MAX_RESPONSE_BYTES + 1)
    except urllib.error.HTTPError as exc:
        raise ContractError(f"HTTP {exc.code} from {url}") from exc
    except (TimeoutError, OSError, urllib.error.URLError) as exc:
        reason = getattr(exc, "reason", exc)
        if isinstance(reason, TimeoutError) or "timed out" in str(reason).lower():
            raise ContractError(f"timeout after {timeout:g}s fetching {url}") from exc
        raise ContractError(f"request failed for {url}: {reason}") from exc
    if len(body) > MAX_RESPONSE_BYTES:
        raise ContractError(f"response from {url} exceeded {MAX_RESPONSE_BYTES} bytes")
    return body


def _decode_json(body: bytes, label: str) -> object:
    try:
        return json.loads(body.decode("utf-8"))
    except UnicodeDecodeError as exc:
        raise ContractError(f"{label}: response is not valid UTF-8") from exc
    except json.JSONDecodeError as exc:
        raise ContractError(f"{label}: malformed JSON: {exc}") from exc


def evaluate_metadata(body: bytes) -> tuple[tuple[str, str], ...]:
    payload = _decode_json(body, "metadata")
    if not isinstance(payload, dict):
        raise ContractError("metadata: expected a JSON object")
    if payload.get("id") != DATASET_ID:
        raise ContractError(
            f"metadata: id {payload.get('id')!r} does not match requested dataset {DATASET_ID!r}"
        )
    columns = payload.get("columns")
    if not isinstance(columns, list) or not columns:
        raise ContractError("metadata: missing required columns list")

    seen: dict[str, str] = {}
    for index, column in enumerate(columns):
        if not isinstance(column, dict):
            raise ContractError(f"metadata: malformed column at index {index}")
        field_name = column.get("fieldName")
        data_type = column.get("dataTypeName")
        if not isinstance(field_name, str) or not field_name.strip():
            raise ContractError(f"metadata: column at index {index} missing fieldName")
        if not isinstance(data_type, str) or not data_type.strip():
            raise ContractError(f"metadata: column {field_name!r} missing dataTypeName")
        seen[field_name] = data_type

    for name, expected_type in REQUIRED_COLUMNS:
        if name not in seen:
            raise ContractError(f"metadata: missing required column {name!r}")
        if seen[name] != expected_type:
            raise ContractError(
                f"metadata: column {name!r} has type {seen[name]!r}, expected {expected_type!r}"
            )
    return tuple((name, seen[name]) for name, _ in REQUIRED_COLUMNS)


def parse_integral_count(value: object) -> int:
    if value is None:
        raise ValueError("missing count")
    if isinstance(value, bool):
        raise ValueError("boolean count")
    if isinstance(value, (int, float)):
        text = str(value)
    elif isinstance(value, str):
        text = value
    else:
        raise ValueError("count must be a string or number")
    if not text or text != text.strip():
        raise ValueError(f"malformed count {value!r}")
    try:
        parsed = Decimal(text)
    except InvalidOperation as exc:
        raise ValueError(f"malformed count {value!r}") from exc
    if not parsed.is_finite():
        raise ValueError(f"non-finite count {value!r}")
    if parsed != parsed.to_integral_value():
        raise ValueError(f"fractional count {value!r}")
    if parsed < 0:
        raise ValueError(f"negative count {value!r}")
    if parsed > MAX_INT:
        raise ValueError(f"count overflow {value!r}")
    return int(parsed)


def evaluate_rows(body: bytes) -> int:
    payload = _decode_json(body, "sample rows")
    if not isinstance(payload, list) or not payload:
        raise ContractError("sample rows: expected a non-empty JSON list")

    problems: list[str] = []
    valid = 0
    for index, row in enumerate(payload):
        if not isinstance(row, dict):
            problems.append(f"row {index}: not a JSON object")
            continue
        breed = row.get("breed")
        if not isinstance(breed, str) or not breed.strip() or breed != breed.strip():
            problems.append(f"row {index}: missing or malformed breed")
            continue
        try:
            parse_integral_count(row.get("count_o_objectid"))
        except ValueError as exc:
            problems.append(f"row {index} ({breed!r}): {exc}")
            continue
        valid += 1

    if problems:
        raise ContractError("sample rows: " + "; ".join(problems[:5]))
    return valid


def check(fetch: Fetch, timeout: float) -> ContractReport:
    try:
        metadata = evaluate_metadata(fetch(METADATA_URL, timeout))
        rows = evaluate_rows(fetch(ROWS_URL, timeout))
        _ = metadata
        return ContractReport(ok=True, sample_rows=rows)
    except ContractError as exc:
        return ContractReport(ok=False, error=str(exc))


def main(argv: Sequence[str] | None = None, fetch: Fetch = fetch_bytes) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--timeout",
        type=float,
        default=DEFAULT_TIMEOUT_SECONDS,
        help=f"per-request timeout in seconds (default: {DEFAULT_TIMEOUT_SECONDS:g})",
    )
    args = parser.parse_args(argv)
    if args.timeout <= 0:
        parser.error("--timeout must be greater than zero")

    report = check(fetch, args.timeout)
    print(f"=== Dog-breed contract ({DATASET_ID}) ===")
    if report.ok:
        print(
            "  OK: columns breed:text, count_o_objectid:number; "
            f"{report.sample_rows} sample rows parsed as integral counts."
        )
        return 0
    print(f"  FAILED: {report.error}")
    return 1


if __name__ == "__main__":
    sys.exit(main())
