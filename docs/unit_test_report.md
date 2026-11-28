# Unit-Test-Bericht (`agent-suite` – 3-Datenbanken-Architektur)

- **Datum:** 2026-11-28
- **Branch:** `feat/phase2-core-orchestrator`
- **Test-Umgebung:** Python 3 (`sqlite3` 3.53.4) / .NET SDK 10.0.403 (offline ohne NuGet-Cache)

## 1. Python-SQLite-Testsuiten (`core/tests/` & `wiki/tests/`)
- **Befehle:**
  - `python3 -m unittest discover -s core/tests -p "test_*.py" -v`
  - `python3 -m unittest discover -s wiki/tests -p "test_*.py" -v`
- **Ergebnis:** **PASSED** (`Ran 2 tests` in `core/tests` + `Ran 1 test` in `wiki/tests`, Exit-Code 0)
- **Geprüfte Datenbanken:**
  1. `core/data/mock_erp.db`: 16 GoBD-Tabellen, Idempotenz, `PRAGMA foreign_key_check`, Mahnstufe 3 (`KD-10002`), Stornorechnung (`ST-RE-2026-001`), Stornogutschrift (`ST-GS-2026-001`), Prompt-Injection-Notiz (`KD-10005`).
  2. `wiki/data/wiki.db`: Schema (`knowledge_wikiarticle`, `knowledge_articlescreenshot`), Idempotenz, `PRAGMA foreign_key_check`, 6 Artikel, 4 Screenshots, Prompt-Injection-Testartikel.
  3. `core/data/orchestrator.db`: 6 Tabellen (`ErpConnectionProfiles`, `AgentPersonas`, `WorkflowDefinitions`, `CustomToolDefinitions`, `ExternalMcpServers`, `SecurityAuditLogs`), Idempotenz, Personas *Fibi* & *Klaus Werner*.

## 2. Hinweis zur C#-/.NET-Solution (`core/AgentSuite.slnx`)
- Alle C#-Projekte (`AgentSuite.ErpMock`, `AgentSuite.ErpAdapter`, `AgentSuite.WikiReader`, `AgentSuite.Security`, `AgentSuite.Orchestrator`, `AgentSuite.McpServer`) sowie 3 xUnit-Testprojekte sind in `core/AgentSuite.slnx` registriert.
- `dotnet restore` / `dotnet test` konnte in dieser Offline-Container-Umgebung mangels NuGet-Cache und Internetzugang zu `api.nuget.org` nicht ausgeführt werden.
