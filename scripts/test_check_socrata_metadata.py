#!/usr/bin/env python3
"""Deterministic tests for scripts/check_socrata_metadata.py (no network access)."""

from __future__ import annotations

import io
import json
import pathlib
import sys
import unittest
import urllib.error
from contextlib import redirect_stdout
from unittest import mock

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))

import check_socrata_metadata as checker  # noqa: E402

DATASET_ID = "65fr-66s6"


def valid_payload(dataset_id: str = DATASET_ID) -> dict[str, object]:
    return {
        "id": dataset_id,
        "name": "City of Edmonton - Neighbourhoods",
        "rowsUpdatedAt": 1797873897,
        "columns": [
            {"fieldName": "name", "dataTypeName": "text"},
            {"fieldName": "neighbourhood_number", "dataTypeName": "number"},
        ],
    }


def encode(payload: object) -> bytes:
    return json.dumps(payload).encode("utf-8")


class EvaluateMetadataTests(unittest.TestCase):
    def test_valid_response_reports_columns_and_update_time(self) -> None:
        report = checker.evaluate_metadata(DATASET_ID, encode(valid_payload()))

        self.assertTrue(report.ok)
        self.assertEqual(
            report.columns,
            (("name", "text"), ("neighbourhood_number", "number")),
        )
        self.assertEqual(report.updated_at, "2026-12-21T17:24:57Z")
        self.assertIsNone(report.error)

    def test_malformed_json_fails(self) -> None:
        report = checker.evaluate_metadata(DATASET_ID, b"{not valid json")

        self.assertFalse(report.ok)
        self.assertIn("malformed JSON", report.error or "")

    def test_non_object_json_fails(self) -> None:
        report = checker.evaluate_metadata(DATASET_ID, b"[]")

        self.assertFalse(report.ok)
        self.assertIn("JSON object", report.error or "")

    def test_missing_id_or_mismatched_id_fails(self) -> None:
        missing = valid_payload()
        missing.pop("id")
        report = checker.evaluate_metadata(DATASET_ID, encode(missing))
        self.assertFalse(report.ok)
        self.assertIn("metadata id", report.error or "")

        mismatched = valid_payload("gdd9-eqv9")
        report = checker.evaluate_metadata(DATASET_ID, encode(mismatched))
        self.assertFalse(report.ok)
        self.assertIn("does not match", report.error or "")

    def test_missing_name_fails(self) -> None:
        payload = valid_payload()
        payload["name"] = " "
        report = checker.evaluate_metadata(DATASET_ID, encode(payload))

        self.assertFalse(report.ok)
        self.assertIn("name", report.error or "")

    def test_missing_or_empty_columns_fails(self) -> None:
        missing = valid_payload()
        missing.pop("columns")
        report = checker.evaluate_metadata(DATASET_ID, encode(missing))
        self.assertFalse(report.ok)
        self.assertIn("columns", report.error or "")

        empty = valid_payload()
        empty["columns"] = []
        report = checker.evaluate_metadata(DATASET_ID, encode(empty))
        self.assertFalse(report.ok)
        self.assertIn("columns", report.error or "")

    def test_missing_column_field_name_or_type_fails(self) -> None:
        payload = valid_payload()
        payload["columns"] = [{"fieldName": "name"}]
        report = checker.evaluate_metadata(DATASET_ID, encode(payload))
        self.assertFalse(report.ok)
        self.assertIn("dataTypeName", report.error or "")

        payload = valid_payload()
        payload["columns"] = [{"dataTypeName": "text"}]
        report = checker.evaluate_metadata(DATASET_ID, encode(payload))
        self.assertFalse(report.ok)
        self.assertIn("fieldName", report.error or "")

    def test_missing_rows_updated_at_is_reported_as_unknown_not_failure(self) -> None:
        payload = valid_payload()
        payload.pop("rowsUpdatedAt")
        report = checker.evaluate_metadata(DATASET_ID, encode(payload))

        self.assertTrue(report.ok)
        self.assertEqual(report.updated_at, "unknown")


class FetchMetadataTests(unittest.TestCase):
    def test_http_error_becomes_metadata_error(self) -> None:
        error = urllib.error.HTTPError(
            "https://data.edmonton.ca/api/views/65fr-66s6", 503, "unavailable", {}, None
        )
        with mock.patch.object(checker.urllib.request, "urlopen", side_effect=error):
            with self.assertRaisesRegex(checker.MetadataError, "HTTP 503"):
                checker.fetch_metadata(DATASET_ID, 1.0)

    def test_timeout_becomes_metadata_error(self) -> None:
        error = urllib.error.URLError(TimeoutError("timed out"))
        with mock.patch.object(checker.urllib.request, "urlopen", side_effect=error):
            with self.assertRaisesRegex(checker.MetadataError, "timeout"):
                checker.fetch_metadata(DATASET_ID, 2.5)


class MainBehaviourTests(unittest.TestCase):
    def test_success_returns_zero(self) -> None:
        def fetch(dataset_id: str, timeout: float) -> bytes:
            self.assertEqual(timeout, 20.0)
            return encode(valid_payload(dataset_id))

        output = io.StringIO()
        with redirect_stdout(output):
            exit_code = checker.main(["--datasets", DATASET_ID], fetch=fetch)

        self.assertEqual(exit_code, 0)
        self.assertIn("Summary: all 1 datasets returned valid metadata", output.getvalue())
        self.assertIn("Schema: name:text, neighbourhood_number:number", output.getvalue())

    def test_failures_are_aggregated_and_return_non_zero(self) -> None:
        def fetch(dataset_id: str, timeout: float) -> bytes:
            if dataset_id == "ok-dataset":
                return encode(valid_payload(dataset_id))
            if dataset_id == "http-failure":
                raise checker.MetadataError("HTTP 503")
            return b"not json"

        output = io.StringIO()
        with redirect_stdout(output):
            exit_code = checker.main(
                ["--datasets", "ok-dataset", "http-failure", "bad-json"], fetch=fetch
            )

        text = output.getvalue()
        self.assertEqual(exit_code, 1)
        self.assertIn("Summary: 1/3 datasets OK; 2 failed.", text)
        self.assertIn("  - http-failure: HTTP 503", text)
        self.assertIn("  - bad-json: malformed JSON", text)

    def test_default_dataset_list_matches_configured_datasets(self) -> None:
        self.assertEqual(len(checker.DEFAULT_DATASETS), 13)
        self.assertEqual(len(set(checker.DEFAULT_DATASETS)), 13)
        self.assertIn("b7xu-k2x2", checker.DEFAULT_DATASETS)


if __name__ == "__main__":
    unittest.main()
