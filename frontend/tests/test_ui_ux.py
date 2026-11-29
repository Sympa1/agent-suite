#!/usr/bin/env python3
"""UX-, State- und Interaktions-Tests für das entkoppelte Frontend (`frontend/`)."""

from pathlib import Path
import re
import unittest


class FrontendUiUxTests(unittest.TestCase):
    """Prüft UI-Komponenten, Doppelklick-Schutz, Fehlermeldungen und alle 5 UI-Tabs."""

    def test_ui_tabs_accessibility_and_ux_guards(self) -> None:
        frontend_dir = Path(__file__).resolve().parents[1]
        index_html = (frontend_dir / "index.html").read_text(encoding="utf-8")
        app_js = (frontend_dir / "app.js").read_text(encoding="utf-8")

        # Alle 6 Haupt-Tabs vorhanden (inkl. Node-Bibliothek)
        for sBuffyTab in ("chat", "workflows", "library", "tools", "security", "erp"):
            self.assertIn(f'data-tab="{sBuffyTab}"', index_html)
            self.assertIn(f'id="tab-{sBuffyTab}"', index_html)

        # UX-Prüfpunkte: Doppelklick-Sperre, Try/Catch-Fehlerbehandlung und Statusrückmeldung
        self.assertIn("withBusyButton", app_js)
        self.assertIn("btn.disabled = true", app_js)
        self.assertIn("Wird verarbeitet...", app_js)
        self.assertIn('id="customToolStatus"', index_html)
        self.assertIn('id="operatorKeyInput"', index_html)
        self.assertIn("X-AgentSuite-Operator-Key", app_js)
        self.assertIn("Hinweis:", app_js)

        # n8n-artiger Node-Graph Workflow-Builder + Wiederverwendbare Node-Bibliothek
        for sBuffyN8nId in (
            "wfCanvas",
            "wfEdgesSvg",
            "wfNodeInspector",
            "addConditionNodeBtn",
            "addSqlNodeBtn",
            "addAiNodeBtn",
            "loadShoesPresetBtn",
            "nodeSqlInput",
            "nodePromptInput",
            "wfLibrarySidebar",
            "toggleLibrarySidebarBtn",
            "closeLibrarySidebarBtn",
            "closeNodeInspectorBtn",
            "quickCreateLibraryNodeBtn",
            "saveLibraryNodeBtn",
            "renameGroupBtn",
        ):
            self.assertIn(sBuffyN8nId, index_html)
        self.assertIn("n8n-kachel-panel", index_html)
        self.assertIn("lib-node-tile", app_js)
        self.assertIn("n8n-workspace-with-inspector", app_js)
        self.assertIn("createDefaultNodeLibrary", app_js)
        self.assertIn("insertLibraryNodeOnCanvas", app_js)
        self.assertIn("createDefaultWorkflowGraph", app_js)
        self.assertIn("createShoesReturnGraph", app_js)
        self.assertIn("connectPendingPortTo", app_js)
        self.assertIn("pointerdown", app_js)

        iBuffyTryCount = len(re.findall(r"\btry\s*\{", app_js))
        self.assertGreaterEqual(iBuffyTryCount, 7)


if __name__ == "__main__":
    unittest.main()
