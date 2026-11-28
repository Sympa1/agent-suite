# Unit-Test-Bericht (`agent-suite` – Phase 1: Mock-ERP Datenbank)

- **Datum:** 2026-11-28
- **Branch:** `feat/mock-erp-db`
- **Test-Umgebung:** Python 3 (`sqlite3` 3.53.4) / .NET SDK 10.0.403 (offline ohne NuGet-Cache)

## 1. Ausgeführte Tests (`core/tests/test_mock_erp_db.py`)
- **Befehl:** `python3 -m unittest discover -s core/tests -p "test_*.py" -v`
- **Ergebnis:** **PASSED** (`Ran 1 test in ...s`, Exit-Code 0)
- **Geprüfte Kriterien:**
  - Schema-Erstellung aller **16 GoBD-Tabellen** in SQLite (`PRAGMA foreign_keys = ON`, `PRAGMA foreign_key_check` = 0 Verstöße).
  - Idempotentes Seeding (zweimaliger Aufruf von `seed_mock_erp_db` erzeugt identische Datensatzanzahlen).
  - Realistische KMU-Szenarien: 6 Kunden, 12 Artikel, 6 Aufträge (inkl. `PartiallyDelivered`, `Confirmed`, `Draft`), 4 Lieferscheine, 5 Rechnungen (inkl. überfälliger Rechnung mit `DunningLevel = 3` und Liefersperre bei `KD-10002`), GoBD-Stornorechnung (`ST-RE-2026-001` zu `RE-2026-003`), Teil-Gutschrift (`GS-2026-001`), Stornogutschrift (`ST-GS-2026-001` zu `GS-2026-002`), 4 Zahlungen sowie 5 CRM-Notizen (inkl. Indirect-Prompt-Injection-Testnotiz bei `KD-10005`).

## 2. Hinweis zur C#-/.NET-Solution (`core/AgentSuite.slnx`)
- Die EF-Core-Entitäten, `ErpDbContext`, `ErpDbSeeder` (`core/src/AgentSuite.ErpMock/`) und die xUnit-Testsuite (`core/tests/AgentSuite.ErpMock.Tests/`) wurden angelegt.
- `dotnet restore` / `dotnet test` konnte in dieser Offline-Container-Umgebung **nicht** ausgeführt werden, da keine NuGet-Pakete (`Microsoft.EntityFrameworkCore.*`, `xunit`) lokal zwischengespeichert sind und `api.nuget.org` nicht erreichbar ist.
