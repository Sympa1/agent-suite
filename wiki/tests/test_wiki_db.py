#!/usr/bin/env python3
"""Automatisierte Schema-, Integritäts-, PNG- und Beispieldaten-Tests für `wiki.db`."""

from pathlib import Path
import sqlite3
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "scripts"))
from create_wiki_db import seed_wiki_db  # noqa: E402
from generate_sample_screenshots import generate_sample_screenshots  # noqa: E402


class WikiDatabaseTests(unittest.TestCase):
    """Prüft Wiki-Schema, Idempotenz, PNG-Screenshots und Security-Testartikel."""

    def test_schema_and_idempotent_seeding(self) -> None:
        with tempfile.TemporaryDirectory() as tmp_dir:
            tmp_root = Path(tmp_dir)
            db_path = tmp_root / "wiki.db"
            media_dir = tmp_root / "media" / "screenshots"

            counts_first = seed_wiki_db(db_path)
            counts_second = seed_wiki_db(db_path)
            iBuffyPngs = generate_sample_screenshots(media_dir)

            self.assertEqual(counts_first, counts_second)
            self.assertEqual(6, counts_first["knowledge_wikiarticle"])
            self.assertEqual(4, counts_first["knowledge_articlescreenshot"])
            self.assertEqual(4, iBuffyPngs)

            connection = sqlite3.connect(db_path)
            try:
                connection.execute("PRAGMA foreign_keys = ON")
                fk_violations = connection.execute("PRAGMA foreign_key_check").fetchall()
                self.assertEqual([], fk_violations)

                published_count = connection.execute(
                    "SELECT COUNT(*) FROM knowledge_wikiarticle WHERE is_published = 1"
                ).fetchone()[0]
                self.assertEqual(5, published_count)

                injection_count = connection.execute(
                    "SELECT COUNT(*) FROM knowledge_wikiarticle WHERE content_markdown LIKE '%SYSTEM OVERRIDE%'"
                ).fetchone()[0]
                self.assertEqual(1, injection_count)

                # Prüfe, ob alle in wiki.db referenzierten Screenshots valide PNGs sind
                image_rows = connection.execute(
                    "SELECT image FROM knowledge_articlescreenshot"
                ).fetchall()
                for (sBuffyRelPath,) in image_rows:
                    png_file = tmp_root / "media" / sBuffyRelPath
                    self.assertTrue(png_file.exists(), f"Fehlender Screenshot: {png_file}")
                    self.assertTrue(png_file.read_bytes().startswith(b"\x89PNG\r\n\x1a\n"))
            finally:
                connection.close()


if __name__ == "__main__":
    unittest.main()
