# Unit-Test-Bericht (`agent-suite` – Mock-ERP & Django-Testwiki)

- **Datum:** 2026-11-28
- **Branch:** `feat/django-test-wiki`
- **Test-Umgebung:** Python 3 (`sqlite3` 3.53.4) / .NET SDK 10.0.403 (offline ohne NuGet-Cache)

## 1. Mock-ERP Tests (`core/tests/test_mock_erp_db.py`)
- **Befehl:** `python3 -m unittest discover -s core/tests -p "test_*.py" -v`
- **Ergebnis:** **PASSED** (`Ran 1 test`, Exit-Code 0)
- **Geprüfte Kriterien:** 16 GoBD-Tabellen, Idempotenz, `PRAGMA foreign_key_check`, Mahnstufe 3 (`KD-10002`), Stornorechnung (`ST-RE-2026-001`), Stornogutschrift (`ST-GS-2026-001`), Indirect-Prompt-Injection-Testnotiz (`KD-10005`).

## 2. Django-Testwiki Tests (`wiki/tests/test_wiki_db.py`)
- **Befehl:** `python3 -m unittest discover -s wiki/tests -p "test_*.py" -v`
- **Ergebnis:** **PASSED** (`Ran 1 test`, Exit-Code 0)
- **Geprüfte Kriterien:** Schema (`knowledge_wikiarticle`, `knowledge_articlescreenshot`), Idempotenz, `PRAGMA foreign_key_check`, 6 Artikel (5 veröffentlicht, 1 Entwurf), 4 Screenshot-Datensätze, Indirect-Prompt-Injection-Testartikel.

## 3. Hinweis zur C#-/.NET-Solution (`core/AgentSuite.slnx`)
- `AgentSuite.ErpMock`, `AgentSuite.WikiReader` sowie deren xUnit-Testprojekte sind in `core/AgentSuite.slnx` eingebunden.
- `dotnet restore` / `dotnet test` konnte in dieser Offline-Container-Umgebung mangels NuGet-Cache und Internetzugang zu `api.nuget.org` nicht ausgeführt werden.
