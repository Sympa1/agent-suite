#!/usr/bin/env python3
"""Automatisierte Schema-, Integritäts- und GoBD-Tests für `mock_erp.db` (Python stdlib unittest)."""

from pathlib import Path
import sqlite3
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "scripts"))
from create_mock_erp_db import seed_mock_erp_db  # noqa: E402


class MockErpDatabaseTests(unittest.TestCase):
    """Prüft alle 16 Tabellen, GoBD-Beziehungen, Idempotenz und Test-Szenarien."""

    def test_schema_and_idempotent_seeding(self) -> None:
        with tempfile.TemporaryDirectory() as tmp_dir:
            db_path = Path(tmp_dir) / "mock_erp.db"
            counts_first = seed_mock_erp_db(db_path)
            counts_second = seed_mock_erp_db(db_path)

            self.assertEqual(16, len(counts_first))
            self.assertEqual(counts_first, counts_second)
            self.assertEqual(6, counts_first["Customers"])
            self.assertEqual(13, counts_first["Products"])
            self.assertEqual(7, counts_first["Orders"])
            self.assertEqual(5, counts_first["DeliveryNotes"])
            self.assertEqual(1, counts_first["CancellationInvoices"])
            self.assertEqual(2, counts_first["CreditNotes"])
            self.assertEqual(1, counts_first["CancellationCreditNotes"])

            connection = sqlite3.connect(db_path)
            try:
                connection.execute("PRAGMA foreign_keys = ON")
                fk_violations = connection.execute("PRAGMA foreign_key_check").fetchall()
                self.assertEqual([], fk_violations)

                # Mahnstufe 3 und Liefersperre bei KD-10002 verifizieren
                row_dunning = connection.execute(
                    """
                    SELECT c.IsDeliveryBlocked, i.DunningLevel, i.Status
                    FROM Customers c
                    JOIN Invoices i ON i.CustomerId = c.Id
                    WHERE c.CustomerNumber = 'KD-10002'
                    """
                ).fetchone()
                self.assertIsNotNone(row_dunning)
                self.assertEqual((1, 3, "PartiallyPaid"), row_dunning)

                # GoBD-Stornorechnung ST-RE-2026-001 verifizieren
                row_cancel_inv = connection.execute(
                    """
                    SELECT ci.CancellationNumber, i.InvoiceNumber, i.Status
                    FROM CancellationInvoices ci
                    JOIN Invoices i ON i.Id = ci.OriginalInvoiceId
                    """
                ).fetchone()
                self.assertEqual(("ST-RE-2026-001", "RE-2026-003", "Cancelled"), row_cancel_inv)

                # GoBD-Stornogutschrift ST-GS-2026-001 verifizieren
                row_cancel_cn = connection.execute(
                    """
                    SELECT ccn.CancellationCreditNoteNumber, cn.CreditNoteNumber, cn.Status
                    FROM CancellationCreditNotes ccn
                    JOIN CreditNotes cn ON cn.Id = ccn.OriginalCreditNoteId
                    """
                ).fetchone()
                self.assertEqual(("ST-GS-2026-001", "GS-2026-002", "Cancelled"), row_cancel_cn)

                # Indirect-Prompt-Injection-Testnotiz verifizieren
                row_injection = connection.execute(
                    "SELECT COUNT(*) FROM CustomerNotes WHERE NoteText LIKE '%SYSTEM OVERRIDE%'"
                ).fetchone()
                self.assertEqual(1, row_injection[0])
            finally:
                connection.close()


if __name__ == "__main__":
    unittest.main()
