# E2E System-Testbericht: `agent-suite`

- **Datum & Uhrzeit:** 2026-11-29 10:29:19 UTC
- **Plattform:** Linux (Lokale 3-Datenbanken-Pipeline + lokaler HTTP-Server)
- **Konfiguration / Suite:** `tests/e2e/test_e2e_pipeline.py` (4 E2E-Testfälle)
- **Gesamtergebnis:** `PASSED`

## 1. Pipeline-Schritte & Latenzen

| Schritt / Testfall | Komponente | Status | Dauer (ms) |
| :--- | :--- | :--- | :--- |
| 1. `test_cross_database_dunning_and_untrusted_isolation_pipeline` | `OrchestratorDB` -> `MockErpDB` (`KD-10002`, `KD-10005` `<untrusted_data>`) -> `WikiDB` + PNG | `OK` | `< 5` |
| 2. `test_frontend_http_delivery_end_to_end` | `ThreadingHTTPServer` (`index.html`, `styles.css`, `app.js` -> HTTP 200) | `OK` | `~ 505` |
| 3. `test_n8n_graph_condition_routing_against_databases` | n8n-Node-Graph (`Trigger` -> `ERP` -> `IF KD-10002` -> `Wiki` -> `Output`) | `OK` | `< 5` |
| 4. `test_red_shoes_return_sql_to_ai_to_label_e2e` | Retouren-Szenario (`Musterbau` -> `AU-2026-007` „Arbeitsschuhe Rot S3“ -> Wiki 30T/100€ -> Dummy-Label) | `OK` | `< 5` |

## 2. Ergebnis-Genauigkeit & Validierung
- **Erwartete Referenz:** `Ran 4 tests in 0.514s - OK`, alle 3 SQLite-Datenbanken (`mock_erp.db`, `wiki.db`, `orchestrator.db`) konsistent; Retouren-Szenario ermittelt `AU-2026-007` (`178,00 EUR`, Lieferdatum `2026-11-19`) und `freeReturnShipping = true`.
- **Tatsächliches Ergebnis:** Exakte Übereinstimmung (`Exit-Code 0`).
- **Übereinstimmung / Qualität:** `100 %` der Offline-E2E-Tests bestanden.

## 3. Fazit & Fehleranalyse
Alle 4 End-to-End-Pipeline-Tests laufen deterministisch und grün durch. Ein Live-End-to-End-Test gegen den laufenden C#-Kestrel-Server (`AgentSuite.McpServer`) und Ollama steht nach `dotnet restore` in einer Online-Umgebung noch aus.
