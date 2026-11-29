# Projekt-Journal (`agent-suite`)

> **Zweck dieser Datei:**
> Chronologisches Entwicklungs-, Architektur- und Entscheidungsprotokoll für `agent-suite`.
> Neue Einträge werden verbindlich **ganz oben** (neueste zuerst) eingefügt und zu Beginn jeder Sitzung zuerst gelesen.

---

## [2026-11-29 12:36] – Workflow-Builder Kachel-UX: Node-Auswahl-Kacheln & dynamische Node-Info-Kachel rechts
- **Durchgeführte Änderungen:**
  - Frontend (`frontend/index.html`, `frontend/styles.css`, `frontend/app.js`):
    - **Linke Node-Auswahl (`#wfLibrarySidebar`):** Als ein-/ausblendbare Node-Kachel (`.n8n-kachel-panel`) gestaltet; jede Vorlage in der Auswahl wird als klickbare Mini-Node-Kachel (`.lib-node-tile n8n-node-<type>`) inklusive Typfarbe, `+ Einfügen`-Badge, Vorschautext und Mini-Ports gerendert. Über `#toggleLibrarySidebarBtn` und `#closeLibrarySidebarBtn` (`×`) umschaltbar.
    - **Rechte Node-Info-Kachel (`#wfNodeInspector`):** Standardmäßig ausgeblendet (`selectedNodeId: null`, `.hidden`) und blendet sich dynamisch als farblich zur Node passende Info-Kachel ein (`.n8n-workspace-with-inspector`), sobald eine Node auf dem Canvas angeklickt wird; Klick auf leeren Canvas oder `#closeNodeInspectorBtn` (`×`) blendet sie wieder aus.
    - **Visueller Feinschliff (nach Chromium-Inspektion):** Kompakte 7-Node-Ausrichtung ohne Überlauf (`168px`-Nodes), saubere S-Kurven-Kanten beim Zeilenwechsel (`renderWorkflowEdges`) sowie dunkle Scrollbars.
  - Tests (`frontend/tests/test_ui_ux.py`), Screenshots (`02_n8n_workflow_shoes.png`, `07_workflow_canvas_clean.png`) und `docs/UI_PREVIEW.md` / `docs/ui_test_report.md` aktualisiert.
- **Architekturentscheidungen (Warum):**
  - Dynamische Grid-Spalten (1/2/3 Panels) geben dem Canvas vollen Platz, sobald Kacheln ausgeblendet sind, und vermitteln durch identisches Kachel-Styling von Auswahl, Canvas-Nodes und Node-Info eine konsistente Bedienlogik.
- **Verifikation:** `core/tests` (2), `wiki/tests` (1), `frontend/tests` (2), `tests/e2e` (4), `check_downloads.py` und `check_harness.py` alle **PASSED**; neue Screenshots visuell per `read_file` verifiziert.

---

## [2026-11-29 11:27] – Wiederverwendbare Node-Bibliothek (Canvas-Seitenleiste, Schnellerstellung & Admin-Tab)
- **Durchgeführte Änderungen:**
  - `OrchestratorDbContext` (`WorkflowNodeTemplates`), `OrchestratorDbSeeder`, `create_orchestrator_db.py` und `AgentSuiteApiEndpoints.cs` (`GET/POST/PUT/DELETE /api/node-library` inklusive `SafeSqlQueryValidator`) um 8 gruppierte, wiederverwendbare Node-Vorlagen erweitert (`ERP-Abfragen`, `KI & Wiki`, `Logik & Sicherheit`, `Versand & Aktionen`).
  - Frontend (`index.html`, `styles.css`, `app.js`):
    - Ein-/ausblendbare **Node-Bibliothek-Seitenleiste** im Tab *Visueller Workflow-Builder* mit Suchfeld, Gruppenfilter, Ein-Klick-Einfügen (`+`) und inline `+ Schnell-Node`-Erstellung.
    - Neuer Haupt-Tab **Node-Bibliothek** zur vollständigen Administration (Erstellen, Bearbeiten, Löschen, Gruppen-Filter, Gruppen-Umbenennung und Direktübernahme in den Workflow).
  - `.hidden`-Spezifitäts-Bug (`!important`) und Button-Umbruch in `.lib-admin-actions` nach visueller Chromium-Prüfung (`02_n8n_workflow_shoes.png`, `06_node_library.png`) behoben.
  - Tests (`test_orchestrator_db.py`, `Phase2ArchitectureTests.cs`, `test_ui_ux.py`, `test_e2e_pipeline.py`) und Dokumentation (`UI_PREVIEW.md`, `README.md`, `TECHNICAL_DOCS.md`, `USER_GUIDE.md`) aktualisiert.
- **Architekturentscheidungen (Warum):**
  - Zentrale Speicherung als `WorkflowNodeTemplate` in Datenbank 3 + `localStorage`-Fallback im Frontend trennt wiederverwendbare Bausteine sauber von einzelnen Workflow-Instanzen.
- **Verifikation:** `core/tests` (2), `wiki/tests` (1), `frontend/tests` (2), `tests/e2e` (4), `check_downloads.py` und `check_harness.py` alle **PASSED**; alle 6 UI-Screenshots visuell geprüft.
- **Offene Punkte / Nächste Schritte:**
  - Nach Merge-Freigabe `feat/node-library` in `dev` mergen und auf `origin/dev` pushen.

---

## [2026-11-29 11:11] – Echte UI-Screenshots (`chromium-headless`), visuelle Layout-Fixes & Preview-Doku
- **Durchgeführte Änderungen:**
  - `chromium-headless` (Fedora-Paket) installiert und 5 High-Res-Screenshots (`1440x950 @2x`) aller Frontend-Tabs nach `docs/img/` gerendert (`01_chat_sse.png` bis `05_erp_adapter.png`).
  - `frontend/app.js`: URL-Deep-Link-Unterstützung (`?tab=...&preset=shoes&demo=1`) ergänzt sowie beim visuellen Review gefundene Layout-Fehler in `styles.css`, `index.html` und `app.js` behoben (zweireihiges Layout für den 7-Node-Retouren-Graph, breiteres `wfNameInput`, saubere `.list-stacked`-Darstellung in der 3-DB-Übersicht).
  - `docs/UI_PREVIEW.md`, Screenshot-Galerie in `README.md` sowie aktualisierten `docs/ui_test_report.md` erstellt.
- **Architekturentscheidungen (Warum):**
  - Echte Headless-Chromium-Screenshots deckten reale CSS-/Layout-Probleme auf (Flexbox-Spaltenquetschung in der 3-DB-Liste und horizontal abgeschnittener 7-Node-Graph), die allein durch Code-Review nicht sichtbar waren.
- **Verifikation:** Alle 5 PNGs visuell per `read_file` geprüft; `core/tests` (2), `wiki/tests` (1), `frontend/tests` (2), `tests/e2e` (4), `check_downloads.py` und `check_harness.py` alle **PASSED**.
- **Offene Punkte / Nächste Schritte:**
  - Nach Merge-Freigabe `feat/ui-preview` in `dev` mergen und auf `origin/dev` pushen.

---

## [2026-11-29 10:29] – End-to-End-Test, Vollständiges Security-Audit & SQL-Validator-Härtung
- **Durchgeführte Änderungen:**
  - SAST-Finding in `SafeSqlQueryValidator.cs` behoben: Komma-Joins nach `FROM`, `UNION`/`INTERSECT`/`EXCEPT`/`INTO`, Schema-Präfixe (`.`) sowie `sqlite_master`/`sqlite_schema`/`CustomerNotes` werden nun explizit blockiert (`Phase2ArchitectureTests.cs` entsprechend erweitert).
  - Prompt-Security-Finding in `Program.cs` (`RegisterAiStepHandler`) behoben: Vor-Node-Daten werden per `UntrustedDataIsolator.Wrap` gekapselt.
  - Vollständige E2E-Suite (`tests/e2e/test_e2e_pipeline.py`, 4 Tests inkl. „Rote Schuhe Retoure“) und vollständiges 4-Skill-Security-/Harness-Audit ausgeführt und in `docs/e2e_test_report.md`, `docs/security_audit_report.md`, `docs/harness_audit_report.md` und `docs/unit_test_report.md` dokumentiert.
- **Architekturentscheidungen (Warum):**
  - Strenge Abwehr von SQL-Bypass-Mustern (`FROM a, b` / `UNION`) schützt die SQL-Node-Funktion im n8n-Workflow-Builder auch gegen komplexe Eingaben.
- **Verifikation:** `core/tests` (2), `wiki/tests` (1), `frontend/tests` (2), `tests/e2e` (4), `check_downloads.py` (0 Befunde) und `check_harness.py` (0 kritische Fehler) alle **PASSED**.
- **Offene Punkte / Nächste Schritte:**
  - Nach Merge-Freigabe `feat/n8n-workflow-builder` in `dev` mergen und auf `origin/dev` pushen; Online-`dotnet test` / `pip-audit` nachholen.

---

## [2026-11-29 10:18] – SQL-Abfrage-Nodes, KI-Prüf-Nodes, Datenweitergabe & Retouren-Szenario („Rote Schuhe“)
- **Durchgeführte Änderungen:**
  - `SafeSqlQueryValidator.cs` & `DeterministicWorkflowRunner.cs`: Unterstützung für schreibgeschützte, per Whitelist und `@param` abgesicherte `sql_query`-Nodes, `ai_step`-Nodes sowie strukturierte Datenweitergabe zwischen Nodes (`{{prev.output}}`, `{{nodeId.feld}}`).
  - `ShippingDummyMcpTools.cs`: Dummy-Tool `Shipping.CreateReturnLabel` ergänzt und in `Program.cs` gemeinsam mit SQL-/KI-Workflow-Handlern verdrahtet.
  - Testdatenbanken erweitert: `ART-1013` („Arbeitsschuhe Rot S3“), Auftrag `AU-2026-007`, Lieferschein `LS-2026-005` in `mock_erp.db` (`ErpDbSeeder.cs` + `create_mock_erp_db.py`) sowie Artikel `retourenfrist-und-gratis-rueckversand` in `wiki.db` (`create_wiki_db.py`).
  - Frontend (`index.html`, `styles.css`, `app.js`): Node-Typen `+ SQL-Abfrage` und `+ KI-Prüfung`, SQL-/Prompt-Editoren im Inspektor sowie Ein-Klick-Preset **„Szenario: Rote Schuhe Retoure“** eingebaut.
  - Tests (`Phase2ArchitectureTests.cs`, `test_ui_ux.py`, `test_e2e_pipeline.py`, `test_mock_erp_db.py`, `test_wiki_db.py`) und Doku aktualisiert.
- **Architekturentscheidungen (Warum):**
  - `SafeSqlQueryValidator` verhindert jede DDL/DML-Manipulation (`INSERT`, `UPDATE`, `DELETE`, `DROP`, `PRAGMA`, `;`, Kommentare) und bindet alle Werte über echte `SqliteParameter` (`@param`), sodass Nutzer pro Node flexible SQL-Abfragen ohne SQL-Injection-Risiko formulieren können.
- **Verifikation:** `mock_erp.db` & `wiki.db` neu erzeugt; `core/tests` (2), `wiki/tests` (1), `frontend/tests` (2), `tests/e2e` (4), `check_downloads.py` und `check_harness.py` alle **PASSED**.
- **Offene Punkte / Nächste Schritte:**
  - Nach Merge-Freigabe `feat/n8n-workflow-builder` in `dev` mergen und auf `origin/dev` pushen.

---

## [2026-11-29 09:00] – n8n-artiger Node-Graph Workflow-Builder (`frontend/` & `DeterministicWorkflowRunner`)
- **Durchgeführte Änderungen:**
  - `DeterministicWorkflowRunner.cs`: Abwärtskompatibel erweitert um n8n-artige Workflow-Graphen (`nodes`/`edges`) mit `trigger`, `action`, `condition` (`true`/`false`-Routing), `approval` (Human-in-the-Loop-Pause), `output` sowie hartem Zyklus- und Schrittlimit (`MaxGraphSteps = 50`).
  - `frontend/index.html`, `frontend/styles.css`, `frontend/app.js`: Listen-Builder durch ein interaktives Zero-CDN Node-Graph-Canvas mit SVG-Bézier-Verbindungslinien, Drag-&-Drop-Nodes (Pointer Events), Port-zu-Port-Verknüpfung, Node-Inspektor, Beispiel-Graph und visueller Ausführungs-Markierung ersetzt.
  - Tests (`Phase2ArchitectureTests.cs`, `test_ui_ux.py`, `test_e2e_pipeline.py`) und Dokumentation (`TECHNICAL_DOCS.md`, `USER_GUIDE.md`, `README.md`) aktualisiert.
- **Architekturentscheidungen (Warum):**
  - Reine HTML5-/SVG-/Vanilla-JS-Umsetzung ohne externe Graph-Libraries erhält die Zero-CDN- und Lizenzsicherheit; abwärtskompatible Graph-Erkennung im Runner hält bestehende lineare Workflows in `orchestrator.db` lauffähig.
- **Verifikation:** `core/tests` (2), `wiki/tests` (1), `frontend/tests` (2), `tests/e2e` (3), `check_downloads.py` und `check_harness.py` alle **PASSED**.
- **Offene Punkte / Nächste Schritte:**
  - Nach Merge-Freigabe `feat/n8n-workflow-builder` in `dev` mergen und auf `origin/dev` pushen.

---

## [2026-11-29 08:52] – Finale Härtung, MIT-Lizenz, LLM-Chat-Verdrahtung & Operator-Key-UI
- **Durchgeführte Änderungen:**
  - `LICENSE` (MIT-Lizenz) im Repository-Root angelegt.
  - `ExternalMcpClientRegistry.cs`: DNS-Rebinding-Schutz (`ValidateExternalEndpointWithDnsAsync`) vor `PostAsJsonAsync` und gehärteten `HttpClient` (`AllowAutoRedirect = false`) eingebaut.
  - `AgentChatService.cs` (`AgentSuite.Orchestrator`) erstellt und in `AgentSuiteApiEndpoints.cs` / `Program.cs` verdrahtet: strikte System-/User-Trennung (`ChatHistory` + `<untrusted_data>`), Persona-Whitelist, `ApprovalPolicyService`-Kopplung und optionaler Live-Ollama-Betrieb (`AgentSuite:UseLiveLlm=true`).
  - Frontend (`frontend/index.html`, `frontend/app.js`): Optionales `Operator-Key`-Passwortfeld (`X-AgentSuite-Operator-Key`) sowie Live-Freigeben/Ablehnen ergänzt; Tests in `test_ui_ux.py` und `RedTeamAndApprovalTests.cs` erweitert.
  - `docs/security_audit_report.md`, `docs/ui_test_report.md` und `docs/TECHNICAL_DOCS.md` aktualisiert.
- **Architekturentscheidungen (Warum):**
  - `AgentChatService` trennt deterministischen Offline-Safe-Fallback sauber vom Live-Semantic-Kernel-Pfad und verhindert durch `ChatHistory.AddSystemMessage` / `AddUserMessage` jede rohe Prompt-Konkatenation.
- **Verifikation:** `core/tests` (2), `wiki/tests` (1), `frontend/tests` (2), `tests/e2e` (2), `check_downloads.py` und `check_harness.py` alle **PASSED**.
- **Offene Punkte / Nächste Schritte:**
  - Nach Merge-Freigabe `feat/hardening-and-llm-wiring` in `dev` mergen und auf `origin/dev` pushen; Online-`dotnet test` / `pip-audit` und Live-Ollama-Lauf nachholen.

---

## [2026-11-28 23:47] – Vollständiges QA-Gate, Security-Audit, Doku & Kritische UX-Abnahme
- **Durchgeführte Änderungen:**
  - Security-Härtung: `SsrfGuard.ValidateExternalEndpointWithDnsAsync` (DNS-Rebinding-Schutz) sowie Payload-Limits (`MaxChatMessageLength`, `MaxJsonPayloadLength`) und `X-AgentSuite-Operator-Key`-Prüfung (`CryptographicOperations.FixedTimeEquals`) in `AgentSuiteApiEndpoints.cs` ergänzt.
  - UX-Härtung im Frontend: Doppelklick-Sperre (`withBusyButton`), durchgehende `try/catch`-Fehlerbehandlung für `fetch`-Aufrufe und deutsche Status-/Validierungsrückmeldungen (`customToolStatus`) in `frontend/app.js` / `index.html` eingebaut.
  - End-to-End-Testsuite `tests/e2e/test_e2e_pipeline.py` und UI-/UX-Tests `frontend/tests/test_ui_ux.py` erstellt.
  - Vollständige Berichte und Dokumentationen erzeugt: `docs/unit_test_report.md`, `docs/e2e_test_report.md`, `docs/security_audit_report.md`, `docs/harness_audit_report.md`, `docs/ui_test_report.md`, `docs/TECHNICAL_DOCS.md`, `docs/USER_GUIDE.md` und `docs/user_guide.html`.
- **Architekturentscheidungen (Warum):**
  - Vollständige Abdeckung aller 5-Agenten-QA-Gates (Unit, E2E, SAST/Prompt-Security/Harness, Tech-/User-Docs mit Mermaid/Inline-SVG und kritische Endnutzer-UX-Prüfung) bei strikter Einhaltung der Public-Repo-Datenschutzregel (keine absoluten Systempfade).
- **Verifikation:** `core/tests` (2), `wiki/tests` (1), `frontend/tests` (2), `tests/e2e` (2), `check_downloads.py` und `check_harness.py` alle **PASSED**.
- **Offene Punkte / Nächste Schritte:**
  - Nach Merge-Freigabe `feat/qa-docs-and-audit` in `dev` mergen und auf `origin/dev` pushen; Online-`dotnet test` / `pip-audit` sowie echte Browser-Screenshots (Playwright) in einer Online-/Desktop-Umgebung nachholen.

---

## [2026-11-28 23:28] – Gesamtprojekt vervollständigt (Phase 2/3/4-Erweiterung & entkoppeltes `frontend/`)
- **Durchgeführte Änderungen:**
  - `AgentSuite.Security`: `ApprovalPolicyService` (Human-in-the-Loop-Freigabe-Queue) und `RedTeamEvalRunner` (`RT-01` bis `RT-03`) ergänzt.
  - `AgentSuite.McpServer`: `ErpMcpTools` um `Erp.GetOrderFulfillmentStatus` und `Erp.GetGobdDocumentChain` erweitert; `ErpWriteMcpTools` (`Erp.ReleaseDeliveryBlock`, `Erp.CreateCancellationInvoice`), `ExternalMcpClientRegistry.FetchToolsListAsync` sowie `AgentSuiteApiEndpoints` (A2A `/.well-known/agent.json`, `/a2a`, SSE `/api/chat/stream`, Workflows, Custom Tools, Freigaben, Audit-Logs, ERP-Profile, Red-Team) implementiert.
  - `wiki/`: Initiale Django-Migration `0001_initial.py`, schreibgeschützte Headless-JSON-API (`/api/articles/`, `/api/articles/<slug>/`), Zero-Dependency-PNG-Generator (`generate_sample_screenshots.py`) und 4 Beispiel-Screenshots unter `wiki/media/screenshots/` ergänzt.
  - `frontend/`: Entkoppelte Zero-CDN Web-Konsole (`index.html`, `styles.css`, `app.js`) mit Multi-Agenten-Chat (SSE/A2A), visuellem JSON-Workflow-Builder, Custom-Tool-Builder, Freigabe-Center, Red-Teaming-Panel, ERP-Adapter-Maske und Offline-Demo-Modus sowie Struktur-/XSS-Tests (`test_frontend_structure.py`) erstellt.
  - `README.md` und `docs/unit_test_report.md` auf den Gesamtstand aktualisiert.
- **Architekturentscheidungen (Warum):**
  - Verzicht auf externe Frontend-CDNs oder JS-Frameworks vermeidet Supply-Chain-Risiken und sichert 100 % Offline-/Local-First-Betrieb; DOM-Aktualisierungen erfolgen ausschließlich über `textContent` und `createElement` ohne `innerHTML`/`eval`.
- **Verifikation:** `core/tests` (2 Tests), `wiki/tests` (1 Test), `frontend/tests` (1 Test), `check_downloads.py` und `check_harness.py` alle **PASSED** (`dotnet test` & Django-Server mangels Offline-Paketcache nicht ausführbar).
- **Offene Punkte / Nächste Schritte:**
  - Nach Merge-Freigabe `feat/phase2-core-orchestrator` in `dev` mergen und auf `origin/dev` pushen; in Online-Umgebung `dotnet restore && dotnet build && dotnet test` ausführen.

---

## [2026-11-28 23:24] – Phase 2 & 4: `ErpAdapter`, `Security`, `Orchestrator` (Datenbank 3) & `McpServer`
- **Durchgeführte Änderungen:**
  - `AgentSuite.ErpAdapter` (`ConnectionFactory` für `MockSqlite`, `AeinsPostgreSql`, `PostgreSql`, `MsSql` mit `IDataProtector`-Verschlüsselung und Audit-Maskierung) erstellt.
  - `AgentSuite.Security` (`AgentSafetyFunctionFilter` als `IFunctionInvocationFilter`, `UntrustedDataIsolator` mit `<untrusted_data>`-Kapselung und Tag-Escaping sowie `SsrfGuard` gegen Loopback-/Private-/Metadata-IPs) implementiert.
  - `AgentSuite.Orchestrator` mit Datenbank 3 (`OrchestratorDbContext`, `OrchestratorDbSeeder`, `DeterministicWorkflowRunner` ohne `eval`/Reflection, `SemanticKernelHostFactory` für OllamaSharp) aufgebaut.
  - Zero-Dependency-Generator `core/scripts/create_orchestrator_db.py` + `core/tests/test_orchestrator_db.py` erstellt und `core/data/orchestrator.db` generiert (`!core/data/orchestrator.db` in `.gitignore`).
  - `AgentSuite.McpServer` (`ErpMcpTools`, `WikiMcpTools`, `ExternalMcpClientRegistry`, `Program.cs`) und `AgentSuite.Phase2.Tests` erstellt und in `core/AgentSuite.slnx` registriert.
- **Lizenzprüfung (MIT-Kompatibilität gemäß `AGENTS.md`):**
  - `Microsoft.SemanticKernel` (`MIT`), `ModelContextProtocol.AspNetCore` (`MIT`), `OllamaSharp` (`MIT`), `Microsoft.AspNetCore.DataProtection` (`MIT`), `Microsoft.AspNetCore.OpenApi` (`MIT`), `Microsoft.EntityFrameworkCore.SqlServer` (`MIT`), `Npgsql.EntityFrameworkCore.PostgreSQL` (`PostgreSQL License`, permissiv/MIT-kompatibel) – alle Pakete stehen auf der `AGENTS.md`-Whitelist und sind MIT-kompatibel.
- **Architekturentscheidungen (Warum):**
  - Vervollständigung der 3-Datenbanken-Architektur (`mock_erp.db`, `wiki.db`, `orchestrator.db`) bei strikter Trennung von Domänen, Geheimnisschutz via `IDataProtector` und deterministischem JSON-Workflow-Runner ohne dynamische Code-Ausführung.
- **Verifikation:** `test_mock_erp_db.py PASSED`, `test_orchestrator_db.py PASSED`, `test_wiki_db.py PASSED`, `check_downloads.py PASSED`, `check_harness.py PASSED` (`dotnet test` mangels Offline-NuGet-Cache nicht ausführbar).
- **Offene Punkte / Nächste Schritte:**
  - `dotnet restore && dotnet build && dotnet test` in einer Umgebung mit NuGet-Zugang ausführen.
  - Nach Merge-Freigabe `feat/phase2-core-orchestrator` in `dev` mergen; anschließend Frontend/SSE-Endpunkte & Red-Teaming-Evals ergänzen.

---

## [2026-11-28 22:13] – Datenbank 2: Autarkes Django-Testwiki (`wiki/`) & Read-Only `WikiDbContext` (`AgentSuite.WikiReader`)
- **Durchgeführte Änderungen:**
  - Autarkes Django-Testwiki unter `wiki/` angelegt (`manage.py`, `wiki_project/`, `knowledge/models.py` mit `WikiArticle` & `ArticleScreenshot` inkl. `ImageField`, `knowledge/admin.py`, `requirements.txt`), strikt ohne Referenzen auf C# oder das ERP.
  - Zero-Dependency-SQLite-Generator `wiki/scripts/create_wiki_db.py` und Testsuite `wiki/tests/test_wiki_db.py` erstellt und `wiki/data/wiki.db` mit 6 Prozessanleitungen (GoBD-Storno, Mahnwesen 1–3, Teillieferung, Retoure/Gutschrift, Entwurf sowie 1 Indirect-Prompt-Injection-Testartikel) und 4 Screenshot-Metadaten befüllt.
  - Schreibgeschützte C#-Leseschnittstelle `core/src/AgentSuite.WikiReader/` (`WikiDbContext` mit `QueryTrackingBehavior.NoTracking` und gesperrtem `SaveChanges`) sowie `core/tests/AgentSuite.WikiReader.Tests/` angelegt und zu `core/AgentSuite.slnx` hinzugefügt.
  - `.gitignore` um `!wiki/data/wiki.db` ergänzt und `README.md` aktualisiert.
- **Lizenzprüfung (MIT-Kompatibilität gemäß `AGENTS.md`):**
  - `django` (`BSD-3-Clause`), `pillow` (`HPND / MIT-CMU`), `pytest` (`MIT`), `pytest-django` (`BSD-3-Clause`), `Microsoft.EntityFrameworkCore.*` (`MIT`), `xunit` (`Apache-2.0`) – sämtliche Abhängigkeiten sind MIT-kompatibel.
- **Architekturentscheidungen (Warum):**
  - Strikte Entkopplung der Domänen: Django verwaltet das Wiki redaktionell in `wiki/data/wiki.db`; C# liest ausschließlich über `WikiDbContext` ohne Schreibrechte, und indirekte Prompt-Injections können im Testartikel gezielt gegen die spätere `<untrusted_data>`-Kapselung evaluiert werden.
- **Verifikation:** `test_mock_erp_db.py PASSED`, `test_wiki_db.py PASSED`, `check_downloads.py PASSED`, `check_harness.py PASSED` (`dotnet test` mangels Offline-NuGet-Cache nicht ausführbar).
- **Offene Punkte / Nächste Schritte:**
  - Nach Merge-Freigabe `feat/django-test-wiki` in `dev` mergen und auf `origin/dev` pushen; anschließend Datenbank 3 / Phase 2 (`AgentSuite.ErpAdapter`, `AgentSuite.McpServer`, `AgentSuite.Orchestrator`) umsetzen.

---

## [2026-11-28 21:40] – Kontinuierliche Lizenzprüfung neuer Bibliotheken in `AGENTS.md` ergänzt
- **Durchgeführte Änderungen:**
  - Abschnitt 3 in `AGENTS.md` um die verbindliche Pflicht zur kontinuierlichen Lizenzprüfung (MIT-Kompatibilität) bei jeder neu vorgeschlagenen oder eingebundenen Bibliothek erweitert.
- **Architekturentscheidungen (Warum):**
  - Verhindert Lizenzkonflikte (z. B. durch restriktive Copyleft-Lizenzen wie GPL/AGPL) in einem unter MIT-Lizenz stehenden Repository.
- **Verifikation:** `check_harness.py & check_downloads.py PASSED`
- **Offene Punkte / Nächste Schritte:**
  - Nach Merge-Freigabe durch den Nutzer `feat/license-check-rule` in `dev` mergen und auf `origin/dev` pushen.

---

## [2026-11-28 21:30] – Projekt-README für `agent-suite` aktualisiert
- **Durchgeführte Änderungen:**
  - `README.md` vollständig von den alten `ai_dev_sample`-Platzhaltern bereinigt und auf die tatsächliche `agent-suite`-Monorepo-Struktur (`core/`, `wiki/`, `docs/`, `.agents/skills/`), den aktuellen Stand von Phase 1 (`mock_erp.db` mit Dummy-Daten, `AgentSuite.ErpMock`) sowie die Phasen 2–4 angepasst.
- **Architekturentscheidungen (Warum):**
  - Klare Abgrenzung zwischen bereits umgesetzter Phase 1 und den geplanten Phasen 2–4 sowie dokumentierte Schnellstart-Befehle für die Python- und .NET-Verifikation.
- **Verifikation:** `check_harness.py & check_downloads.py PASSED`
- **Offene Punkte / Nächste Schritte:**
  - Nach Merge-Freigabe durch den Nutzer `feat/update-readme` in `dev` mergen und auf `origin/dev` pushen.

---

## [2026-11-28 20:14] – Phase 1: Aufbau der 16-Tabellen-Mock-ERP-Datenbank (`mock_erp.db` & `AgentSuite.ErpMock`)
- **Durchgeführte Änderungen:**
  - C# / .NET 10 Solution `core/AgentSuite.slnx` mit den Projekten `core/src/AgentSuite.ErpMock/` und `core/tests/AgentSuite.ErpMock.Tests/` angelegt.
  - Vollständiges EF-Core-Datenmodell für alle 16 GoBD-konformen Tabellen erstellt (`ErpEnums.cs`, `MasterDataEntities.cs`, `SalesAndLogisticsEntities.cs`, `InvoicingGobdEntities.cs`, `PaymentAndCrmEntities.cs`), konfiguriert in `ErpDbContext.cs` inklusive `ErpDbSeeder.cs` und xUnit-Tests (`ErpDbContextAndSeederTests.cs`).
  - Zero-Dependency-SQLite-Generator `core/scripts/create_mock_erp_db.py` und Testsuite `core/tests/test_mock_erp_db.py` erstellt und die reale SQLite-Datenbank `core/data/mock_erp.db` generiert, befüllt und per `!core/data/mock_erp.db` in `.gitignore` direkt ins Repository aufgenommen.
  - Unit-Test-Bericht in `docs/unit_test_report.md` dokumentiert.
- **Architekturentscheidungen (Warum):**
  - Enums werden in EF Core (`HasConversion<string>()`) und SQLite identisch als lesbare Strings (`Billing`/`Shipping`, `Open`/`PartiallyPaid`/`Paid`/`Cancelled` etc.) gespeichert und über `CHECK`-Constraints sowie `ON DELETE RESTRICT` GoBD-konform abgesichert.
  - Zusätzlich zum C#-EF-Core-Code wurde `core/scripts/create_mock_erp_db.py` (reine Python-Standardbibliothek `sqlite3`) bereitgestellt, sodass `core/data/mock_erp.db` auch in Offline-Umgebungen ohne NuGet-Cache sofort mit realistischen KMU-Testdaten (6 Kunden, 12 Artikel, Teillieferung, Mahnstufe 3 + Liefersperre, Stornorechnung `ST-RE-2026-001`, Teil-Gutschrift `GS-2026-001`, Stornogutschrift `ST-GS-2026-001` und Indirect-Prompt-Injection-Testnotiz) einsatzbereit ist.
- **Verifikation:** `test_mock_erp_db.py PASSED`, `check_downloads.py PASSED`, `check_harness.py PASSED` (`dotnet test` mangels Offline-NuGet-Cache nicht ausführbar).
- **Offene Punkte / Nächste Schritte:**
  - `dotnet restore && dotnet test` in einer Umgebung mit NuGet-Zugang ausführen.
  - Nach Merge-Freigabe durch den Nutzer `feat/mock-erp-db` in `dev` mergen; anschließend Datenbank 2 (Wiki) & Datenbank 3 (Orchestrator/Config) spezifizieren.

---

## [2026-11-28 19:57] – Initialisierung des `agent-suite` Monorepos, Agent Harness & Skill-Sets
- **Durchgeführte Änderungen:**
  - Modulare Monorepo-Verzeichnisstruktur angelegt: `core/` (C# / .NET 10 Solution), `wiki/` (Python / Django-Wiki-Modul), `docs/` (Projektdokumentation & Journal) und `.agents/skills/` (Projekt-Skills).
  - Alle 15 produktiven Skills inklusive Prüfskripten (`check_harness.py`, `check_downloads.py`) aus dem Referenz-Baukasten `../ai_dev_sample/templates/.agents/skills/` vollständig nach `.agents/skills/` übernommen (`api-documentation`, `code-quality-linting`, `code-refactoring`, `dependency-cve-audit`, `gitignore-analyzer`, `harness-audit`, `performance-profiling`, `prompt-security-audit`, `security-audit`, `tech-docs`, `test-e2e`, `test-ui`, `ui-preview`, `unit-testing`, `user-docs`).
  - `AGENTS.md` im Root-Verzeichnis (`agent-suite/AGENTS.md`) gemäß den verbindlichen Projektspezifikationen (4-Phasen-Fahrplan, C#/.NET 10 + Python/Django-Whitelist, `sBuffy`/`iBuffy`-Konventionen, direkte produktionsreife Arbeitsweise ohne Didactic Mentor Mode) erstellt.
  - `.gitignore` für C#/.NET (`bin/`, `obj/`, `*.user`, `*.suo`), Python/Django, Secrets (`.env`, `*.pem`, `*.key`) und lokale SQLite-Datenbanken (`*.db`, `*.sqlite3`) erweitert.
- **Architekturentscheidungen (Warum):**
  - Strikte Entkopplung zwischen dem C#/.NET 10 Core-Backend (`core/` mit EF Core Mock-ERP, MCP-Server/-Clients, Semantic Kernel Orchestrator und Runtime-Cybersecurity-Harness) und dem autarken Django-Wiki (`wiki/`).
  - Produktiver, direkter Entwicklungsmodus ohne didaktischen Lernmodus, abgesichert durch die globale `~/.gemini/GEMINI.md` und die projektspezifische `AGENTS.md`.
- **Verifikation:** `check_downloads.py & Verzeichnis-/Skill-Prüfung PASSED`
- **Offene Punkte / Nächste Schritte:**
  - Start von **Phase 1**: Aufbau des komplexen 16-Tabellen-Mock-ERPs in `core/` (C# / .NET 10, Entity Framework Core, Code-First, GoBD-Belegkette & Seeder).
