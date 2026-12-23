#!/usr/bin/env python3
"""Deterministic tests for scripts/check_dog_breed_contract.py (no network access)."""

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

import check_dog_breed_contract as checker  # noqa: E402


def metadata_payload() -> dict[str, object]:
    return {
        "id": checker.DATASET_ID,
        "name": "Dog Breed Count",
        "columns": [
            {"fieldName": "breed", "dataTypeName": "text"},
            {"fieldName": "count_o_objectid", "dataTypeName": "number"},
        ],
    }


def rows_payload() -> list[dict[str, object]]:
    return [
        {"breed": "SHIH TZU", "count_o_objectid": "6634.00"},
        {"breed": "LABRADOR RETRIEVER", "count_o_objectid": "5999.00"},
        {"breed": "BEAGLE", "count_o_objectid": 500},
    ]


def encode(payload: object) -> bytes:
    return json.dumps(payload).encode("utf-8")


class MetadataContractTests(unittest.TestCase):
    def test_current_columns_and_types_pass(self) -> None:
        columns = checker.evaluate_metadata(encode(metadata_payload()))
        self.assertEqual(columns, (("breed", "text"), ("count_o_objectid", "number")))

    def test_missing_required_column_fails(self) -> None:
        payload = metadata_payload()
        payload["columns"] = [{"fieldName": "breed", "dataTypeName": "text"}]
        with self.assertRaisesRegex(checker.ContractError, "missing required column 'count_o_objectid'"):
            checker.evaluate_metadata(encode(payload))

    def test_wrong_column_type_fails(self) -> None:
        payload = metadata_payload()
        payload["columns"] = [
            {"fieldName": "breed", "dataTypeName": "text"},
            {"fieldName": "count_o_objectid", "dataTypeName": "text"},
        ]
        with self.assertRaisesRegex(checker.ContractError, "expected 'number'"):
            checker.evaluate_metadata(encode(payload))

    def test_wrong_dataset_id_fails(self) -> None:
        payload = metadata_payload()
        payload["id"] = "other-dataset"
        with self.assertRaisesRegex(checker.ContractError, "does not match requested dataset"):
            checker.evaluate_metadata(encode(payload))


class RowContractTests(unittest.TestCase):
    def test_current_sample_rows_parse(self) -> None:
        self.assertEqual(checker.evaluate_rows(encode(rows_payload())), 3)

    def test_integral_json_numbers_are_accepted(self) -> None:
        rows = [{"breed": "BEAGLE", "count_o_objectid": 500}, {"breed": "POODLE", "count_o_objectid": 12.0}]
        self.assertEqual(checker.evaluate_rows(encode(rows)), 2)

    def test_fractional_negative_malformed_and_missing_values_fail(self) -> None:
        cases = [
            ({"breed": "FRACTION", "count_o_objectid": "12.50"}, "fractional count"),
            ({"breed": "NEGATIVE", "count_o_objectid": "-1"}, "negative count"),
            ({"breed": "OVERFLOW", "count_o_objectid": "99999999999999999999"}, "overflow"),
            ({"breed": "MALFORMED", "count_o_objectid": "abc"}, "malformed count"),
            ({"breed": "MISSING"}, "missing count"),
            ({"breed": " ", "count_o_objectid": "5"}, "malformed breed"),
            ({"breed": "BOOL", "count_o_objectid": True}, "boolean count"),
        ]
        for row, expected in cases:
            with self.subTest(row=row):
                with self.assertRaisesRegex(checker.ContractError, expected):
                    checker.evaluate_rows(encode([row]))

    def test_empty_rows_fail(self) -> None:
        with self.assertRaisesRegex(checker.ContractError, "non-empty JSON list"):
            checker.evaluate_rows(b"[]")


class CheckAndCliTests(unittest.TestCase):
    def test_check_success_and_failure_are_reported(self) -> None:
        def fetch_success(url: str, timeout: float) -> bytes:
            self.assertEqual(timeout, 20.0)
            return encode(metadata_payload() if "api/views" in url else rows_payload())

        report = checker.check(fetch_success, 20.0)
        self.assertTrue(report.ok)
        self.assertEqual(report.sample_rows, 3)

        def fetch_failure(url: str, timeout: float) -> bytes:
            return encode(metadata_payload() if "api/views" in url else [{"breed": "BAD", "count_o_objectid": "1.5"}])

        failed = checker.check(fetch_failure, 20.0)
        self.assertFalse(failed.ok)
        self.assertIn("fractional count", failed.error or "")

    def test_main_exit_codes(self) -> None:
        def fetch_ok(url: str, timeout: float) -> bytes:
            return encode(metadata_payload() if "api/views" in url else rows_payload())

        output = io.StringIO()
        with redirect_stdout(output):
            self.assertEqual(checker.main([], fetch=fetch_ok), 0)
        self.assertIn("3 sample rows parsed as integral counts", output.getvalue())

        def fetch_bad_metadata(url: str, timeout: float) -> bytes:
            return b"{not json"

        output = io.StringIO()
        with redirect_stdout(output):
            self.assertEqual(checker.main([], fetch=fetch_bad_metadata), 1)
        self.assertIn("FAILED", output.getvalue())

    def test_http_error_becomes_contract_error(self) -> None:
        error = urllib.error.HTTPError(checker.METADATA_URL, 503, "unavailable", {}, None)
        with mock.patch.object(checker.urllib.request, "urlopen", side_effect=error):
            with self.assertRaisesRegex(checker.ContractError, "HTTP 503"):
                checker.fetch_bytes(checker.METADATA_URL, 1.0)

    def test_timeout_becomes_contract_error(self) -> None:
        error = urllib.error.URLError(TimeoutError("timed out"))
        with mock.patch.object(checker.urllib.request, "urlopen", side_effect=error):
            with self.assertRaisesRegex(checker.ContractError, "timeout"):
                checker.fetch_bytes(checker.METADATA_URL, 2.5)


if __name__ == "__main__":
    unittest.main()
