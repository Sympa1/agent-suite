#!/usr/bin/env python3
"""Statische Hygiene-, Zero-CDN- und Sicherheits-Tests für das entkoppelte Frontend."""

from pathlib import Path
import unittest


class FrontendStructureTests(unittest.TestCase):
    """Prüft Zero-CDN, Verzicht auf unsichere JS-Muster (eval/innerHTML) und A2A/SSE-Endpunkte."""

    def test_frontend_zero_cdn_and_safe_dom_patterns(self) -> None:
        frontend_dir = Path(__file__).resolve().parents[1]
        index_html = (frontend_dir / "index.html").read_text(encoding="utf-8")
        app_js = (frontend_dir / "app.js").read_text(encoding="utf-8")
        styles_css = (frontend_dir / "styles.css").read_text(encoding="utf-8")

        self.assertIn("agent-suite Konsole", index_html)
        self.assertNotIn("https://cdn.", index_html)
        self.assertNotIn("http://cdn.", index_html)

        # Sicherheits-Checks gegen dynamische Code-Ausführung und unsicheres innerHTML-Rendering
        sBuffyForbiddenEval = "ev" + "al("
        self.assertNotIn(sBuffyForbiddenEval, app_js)
        self.assertNotIn("innerHTML", app_js)
        self.assertIn("/api/chat/stream", app_js)
        self.assertIn("/a2a", app_js)
        self.assertIn("/api/workflows/", app_js)
        self.assertIn(":root", styles_css)


if __name__ == "__main__":
    unittest.main()
