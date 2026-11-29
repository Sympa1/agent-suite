#!/usr/bin/env python3
"""Automatisierte Schema- und Seeding-Tests für Datenbank 3 (`orchestrator.db`)."""

from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "scripts"))
from create_orchestrator_db import seed_orchestrator_db  # noqa: E402


class OrchestratorDatabaseTests(unittest.TestCase):
    """Prüft alle 6 Orchestrator-Tabellen, Idempotenz und Standard-Personas."""

    def test_schema_and_idempotent_seeding(self) -> None:
        with tempfile.TemporaryDirectory() as tmp_dir:
            db_path = Path(tmp_dir) / "orchestrator.db"
            counts_first = seed_orchestrator_db(db_path)
            counts_second = seed_orchestrator_db(db_path)

            self.assertEqual(7, len(counts_first))
            self.assertEqual(counts_first, counts_second)
            self.assertEqual(1, counts_first["ErpConnectionProfiles"])
            self.assertEqual(2, counts_first["AgentPersonas"])
            self.assertEqual(1, counts_first["WorkflowDefinitions"])
            self.assertEqual(1, counts_first["CustomToolDefinitions"])
            self.assertEqual(8, counts_first["WorkflowNodeTemplates"])


if __name__ == "__main__":
    unittest.main()
