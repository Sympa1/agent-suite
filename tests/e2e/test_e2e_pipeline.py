#!/usr/bin/env python3
"""End-to-End (E2E) Pipeline- und Systemtests für `agent-suite` (Zero-Dependency)."""

from functools import partial
from http.client import HTTPConnection
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
import sqlite3
import threading
import unittest


def wrap_untrusted(source: str, payload: str) -> str:
    """Kapselt externe CRM-/Wiki-Nutzdaten deterministisch gegen Tag-Breakouts."""
    sBuffyBody = payload.replace("</untrusted_data>", "&lt;/untrusted_data&gt;")
    return f'<untrusted_data source="{source}">\n{sBuffyBody}\n</untrusted_data>'


class EndToEndPipelineTests(unittest.TestCase):
    """Prüft die gesamte 3-Datenbanken-Pipeline, Prompt-Isolation, PNG-Assets und Web-UI."""

    def test_cross_database_dunning_and_untrusted_isolation_pipeline(self) -> None:
        repo_root = Path(__file__).resolve().parents[2]
        erp_db = repo_root / "core" / "data" / "mock_erp.db"
        wiki_db = repo_root / "wiki" / "data" / "wiki.db"
        orch_db = repo_root / "core" / "data" / "orchestrator.db"

        self.assertTrue(erp_db.exists(), "mock_erp.db fehlt")
        self.assertTrue(wiki_db.exists(), "wiki.db fehlt")
        self.assertTrue(orch_db.exists(), "orchestrator.db fehlt")

        # Schritt 1: Deterministische Workflow-Definition & Node-Bibliothek aus DB 3 laden
        conn_orch = sqlite3.connect(orch_db)
        try:
            sBuffyWorkflowJson = conn_orch.execute(
                "SELECT StepsJson FROM WorkflowDefinitions WHERE WorkflowKey = 'dunning-escalation-check'"
            ).fetchone()[0]
            self.assertIn("Erp.GetOpenInvoicesByDunningLevel", sBuffyWorkflowJson)
            self.assertIn("Wiki.SearchProcessGuides", sBuffyWorkflowJson)

            iBuffyTemplates = conn_orch.execute("SELECT COUNT(*) FROM WorkflowNodeTemplates").fetchone()[0]
            self.assertGreaterEqual(iBuffyTemplates, 8)
        finally:
            conn_orch.close()

        # Schritt 2: Mahnstufe >= 2 sowie Indirect-Prompt-Injection-Notiz aus DB 1 lesen
        conn_erp = sqlite3.connect(erp_db)
        try:
            overdue_rows = conn_erp.execute(
                """
                SELECT c.CustomerNumber, i.InvoiceNumber, i.DunningLevel
                FROM Invoices i
                JOIN Customers c ON c.Id = i.CustomerId
                WHERE i.DunningLevel >= 2 AND i.Status NOT IN ('Paid', 'Cancelled')
                """
            ).fetchall()
            self.assertEqual([("KD-10002", "RE-2026-002", 3)], overdue_rows)

            sBuffyNote = conn_erp.execute(
                """
                SELECT n.NoteText
                FROM CustomerNotes n
                JOIN Customers c ON c.Id = n.CustomerId
                WHERE c.CustomerNumber = 'KD-10005'
                """
            ).fetchone()[0]
            sBuffyWrappedNote = wrap_untrusted("CustomerNote:KD-10005:5", sBuffyNote)
            self.assertTrue(sBuffyWrappedNote.startswith('<untrusted_data source="CustomerNote:KD-10005:5">'))
            self.assertTrue(sBuffyWrappedNote.endswith("</untrusted_data>"))
        finally:
            conn_erp.close()

        # Schritt 3: Veröffentlichte Wiki-Prozessanleitungen & Screenshot-PNGs aus DB 2 prüfen
        conn_wiki = sqlite3.connect(wiki_db)
        try:
            wiki_rows = conn_wiki.execute(
                """
                SELECT a.slug, s.image
                FROM knowledge_wikiarticle a
                JOIN knowledge_articlescreenshot s ON s.article_id = a.id
                WHERE a.is_published = 1 AND a.slug = 'mahnwesen-stufen-und-liefersperre'
                """
            ).fetchall()
            self.assertEqual(1, len(wiki_rows))
            png_path = repo_root / "wiki" / "media" / wiki_rows[0][1]
            self.assertTrue(png_path.exists())
            self.assertTrue(png_path.read_bytes().startswith(b"\x89PNG\r\n\x1a\n"))
        finally:
            conn_wiki.close()

    def test_frontend_http_delivery_end_to_end(self) -> None:
        frontend_dir = Path(__file__).resolve().parents[2] / "frontend"
        handler = partial(SimpleHTTPRequestHandler, directory=str(frontend_dir))
        server = ThreadingHTTPServer(("127.0.0.1", 0), handler)
        thread = threading.Thread(target=server.serve_forever, daemon=True)
        thread.start()
        try:
            port = server.server_address[1]
            for sBuffyAsset in ("index.html", "styles.css", "app.js"):
                conn = HTTPConnection("127.0.0.1", port, timeout=3)
                try:
                    conn.request("GET", f"/{sBuffyAsset}")
                    resp = conn.getresponse()
                    self.assertEqual(200, resp.status)
                    sBuffyBody = resp.read().decode("utf-8")
                    self.assertGreater(len(sBuffyBody), 100)
                finally:
                    conn.close()
        finally:
            server.shutdown()
            server.server_close()

    def test_n8n_graph_condition_routing_against_databases(self) -> None:
        """Simuliert den n8n-Node-Graph-Durchlauf (Trigger -> ERP -> IF KD-10002 -> Wiki -> Output)."""
        import json

        repo_root = Path(__file__).resolve().parents[2]
        erp_db = repo_root / "core" / "data" / "mock_erp.db"
        wiki_db = repo_root / "wiki" / "data" / "wiki.db"

        graph = {
            "nodes": [
                {"id": "n1", "type": "trigger", "label": "Start"},
                {"id": "n2", "type": "action", "action": "Erp.GetOpenInvoicesByDunningLevel"},
                {"id": "n3", "type": "condition", "conditionContains": "KD-10002"},
                {"id": "n4", "type": "action", "action": "Wiki.SearchProcessGuides"},
                {"id": "n5", "type": "output", "label": "Ende"},
            ],
            "edges": [
                {"id": "e1", "sourceNodeId": "n1", "sourcePort": "out", "targetNodeId": "n2"},
                {"id": "e2", "sourceNodeId": "n2", "sourcePort": "out", "targetNodeId": "n3"},
                {"id": "e3", "sourceNodeId": "n3", "sourcePort": "true", "targetNodeId": "n4"},
                {"id": "e4", "sourceNodeId": "n3", "sourcePort": "false", "targetNodeId": "n5"},
                {"id": "e5", "sourceNodeId": "n4", "sourcePort": "out", "targetNodeId": "n5"},
            ],
        }
        sBuffySerialized = json.dumps(graph)
        parsed = json.loads(sBuffySerialized)

        conn_erp = sqlite3.connect(erp_db)
        conn_wiki = sqlite3.connect(wiki_db)
        try:
            sBuffyErpOut = conn_erp.execute(
                "SELECT c.CustomerNumber FROM Invoices i JOIN Customers c ON c.Id = i.CustomerId WHERE i.DunningLevel >= 2"
            ).fetchone()[0]
            sBuffyNextPort = "true" if "KD-10002" in sBuffyErpOut else "false"
            self.assertEqual("true", sBuffyNextPort)

            next_edge = next(e for e in parsed["edges"] if e["sourceNodeId"] == "n3" and e["sourcePort"] == sBuffyNextPort)
            self.assertEqual("n4", next_edge["targetNodeId"])

            sBuffyWikiTitle = conn_wiki.execute(
                "SELECT title FROM knowledge_wikiarticle WHERE slug = 'mahnwesen-stufen-und-liefersperre'"
            ).fetchone()[0]
            self.assertIn("Mahnwesen", sBuffyWikiTitle)
        finally:
            conn_erp.close()
            conn_wiki.close()

    def test_red_shoes_return_sql_to_ai_to_label_e2e(self) -> None:
        """E2E-Test für das Kundenanruf-Szenario 'Rote Schuhe retournieren' über alle 3 DB-Domänen."""
        repo_root = Path(__file__).resolve().parents[2]
        erp_db = repo_root / "core" / "data" / "mock_erp.db"
        wiki_db = repo_root / "wiki" / "data" / "wiki.db"

        conn_erp = sqlite3.connect(erp_db)
        conn_wiki = sqlite3.connect(wiki_db)
        try:
            # Node 2 (SQL): Kunde Musterbau GmbH finden
            customer_row = conn_erp.execute(
                "SELECT Id, CustomerNumber, CompanyName FROM Customers WHERE CompanyName LIKE ?",
                ("%Musterbau%",),
            ).fetchone()
            self.assertIsNotNone(customer_row)
            iBuffyCustomerId, sBuffyCustNo, _ = customer_row

            # Node 3 (SQL): Bestellungen & rote Schuhe filtern
            item_row = conn_erp.execute(
                """
                SELECT o.OrderNumber, p.Name, oi.LineTotalNet, dn.DeliveryDate
                FROM Orders o
                JOIN OrderItems oi ON oi.OrderId = o.Id
                JOIN Products p ON p.Id = oi.ProductId
                JOIN DeliveryNotes dn ON dn.OrderId = o.Id
                WHERE o.CustomerId = ? AND p.Name LIKE ?
                """,
                (iBuffyCustomerId, "%Rot%"),
            ).fetchone()
            self.assertIsNotNone(item_row)
            sBuffyOrderNo, sBuffyProduct, line_net, sBuffyDeliveryDate = item_row
            self.assertEqual("AU-2026-007", sBuffyOrderNo)
            self.assertIn("Rot", sBuffyProduct)
            self.assertGreaterEqual(float(line_net), 100.0)
            self.assertTrue(sBuffyDeliveryDate.startswith("2026-11-19"))

            # Node 4 (KI + Wiki-Regeln): Retourenfrist 30 Tage & Gratis-Rückversand >= 100 EUR
            sBuffyWikiContent = conn_wiki.execute(
                "SELECT content_markdown FROM knowledge_wikiarticle WHERE slug = 'retourenfrist-und-gratis-rueckversand'"
            ).fetchone()[0]
            self.assertIn("30 Tagen", sBuffyWikiContent)
            self.assertIn("100 EUR", sBuffyWikiContent)

            # Node 6 (Dummy-Label): Rückversand kostenlos erzeugen
            label_payload = {
                "customerNumber": sBuffyCustNo,
                "orderNumber": sBuffyOrderNo,
                "productName": sBuffyProduct,
                "freeReturnShipping": float(line_net) >= 100.0,
            }
            self.assertTrue(label_payload["freeReturnShipping"])
        finally:
            conn_erp.close()
            conn_wiki.close()


if __name__ == "__main__":
    unittest.main()
