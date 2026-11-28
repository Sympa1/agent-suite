# Unit-Test-Bericht (`agent-suite` – Gesamtprojekt)

- **Datum:** 2026-11-28
- **Branch:** `feat/phase2-core-orchestrator`
- **Test-Umgebung:** Python 3 (`sqlite3` 3.53.4) / .NET SDK 10.0.403 (offline ohne NuGet-Cache)

## 1. Python-Testsuiten (`core/tests/`, `wiki/tests/`, `frontend/tests/`)
- **Befehle:**
  - `python3 -m unittest discover -s core/tests -p "test_*.py" -v`
  - `python3 -m unittest discover -s wiki/tests -p "test_*.py" -v`
  - `python3 -m unittest discover -s frontend/tests -p "test_*.py" -v`
- **Ergebnis:** **PASSED** (`core/tests`: 2 Tests, `wiki/tests`: 1 Test, `frontend/tests`: 1 Test – alle Exit-Code 0)
- **Geprüfte Bereiche:**
  1. `core/data/mock_erp.db`: 16 GoBD-Tabellen, Idempotenz, `PRAGMA foreign_key_check`, Mahnstufe 3 (`KD-10002`), Stornorechnung (`ST-RE-2026-001`), Stornogutschrift (`ST-GS-2026-001`), Prompt-Injection-Notiz (`KD-10005`).
  2. `core/data/orchestrator.db`: 6 Tabellen, Idempotenz, Personas *Fibi* & *Klaus Werner*, Workflow & Custom Tool.
  3. `wiki/data/wiki.db` & PNGs: Schema, Idempotenz, `PRAGMA foreign_key_check`, 6 Artikel, 4 valide PNG-Screenshots, Prompt-Injection-Testartikel.
  4. `frontend/`: Zero-CDN, kein `eval()`, kein `innerHTML`, korrekte A2A-/SSE-/Workflow-Endpunkte.

## 2. Hinweis zur C#-/.NET-Solution (`core/AgentSuite.slnx`) & Django-Serverlauf
- Alle 6 C#-Produktivprojekte (`ErpMock`, `ErpAdapter`, `WikiReader`, `Security`, `Orchestrator`, `McpServer`) sowie 3 xUnit-Testprojekte sind in `core/AgentSuite.slnx` eingebunden.
- `dotnet restore` / `dotnet test` und `pytest` (Django) konnten in dieser Offline-Container-Umgebung mangels vorinstallierter/gecachter NuGet- bzw. PyPI-Pakete nicht ausgeführt werden.
