# `agent-suite` – Multi-Agenten- & Unternehmens-Assistenzplattform

> Modulare, lokal und hybrid lauffähige Multi-Agenten-Assistenzplattform auf Basis von **C# (.NET 10)**, **Microsoft Semantic Kernel**, **Ollama** und offenen Standards (**MCP**, **A2A/SSE**). Zum Entwickeln und Testen nutzt sie eine **GoBD-konforme ERP-Testdatenbank samt Dummy-Daten**, ein entkoppeltes **Django-Testwiki mit Beispieldaten** sowie ein integriertes **Runtime-Cybersecurity-Harness**.

---

## Architektur & Strikte Entkopplung (Monorepo)

```text
agent-suite/
├── core/                               # C# / .NET 10 Solution (AgentSuite.slnx)
│   ├── data/
│   │   ├── mock_erp.db                 # DB 1: 16-Tabellen-SQLite-ERP-Testdatenbank (Dummy-Daten)
│   │   └── orchestrator.db             # DB 3: Personas, JSON-Workflows, Custom Tools & Audit-Logs
│   ├── scripts/
│   │   ├── create_mock_erp_db.py       # Deterministischer Zero-Dependency-Generator für mock_erp.db
│   │   └── create_orchestrator_db.py   # Deterministischer Zero-Dependency-Generator für orchestrator.db
│   ├── src/
│   │   ├── AgentSuite.ErpMock/         # EF Core 10 Datenmodell (16 GoBD-Tabellen), ErpDbContext & ErpDbSeeder
│   │   ├── AgentSuite.ErpAdapter/      # ConnectionFactory (aeins/PostgreSQL/MSSQL/SQLite) mit IDataProtector
│   │   ├── AgentSuite.WikiReader/      # Schreibgeschützter EF-Core-Lesekontext (WikiDbContext) auf wiki.db
│   │   ├── AgentSuite.Security/        # IFunctionInvocationFilter, <untrusted_data>, SsrfGuard, Approvals & RedTeam
│   │   ├── AgentSuite.Orchestrator/    # OrchestratorDbContext, Semantic Kernel + OllamaSharp, JSON-Workflow-Runner
│   │   └── AgentSuite.McpServer/       # MCP-Server (/mcp), A2A (/.well-known/agent.json, /a2a) & SSE-APIs
│   └── tests/
│       ├── AgentSuite.ErpMock.Tests/   # xUnit-Tests für ErpDbContext & ErpDbSeeder
│       ├── AgentSuite.WikiReader.Tests/# xUnit-Tests für Read-Only-Erzwingung im WikiDbContext
│       ├── AgentSuite.Phase2.Tests/    # xUnit-Tests für Adapter, Security, Red-Team, Approvals & Workflows
│       ├── test_mock_erp_db.py         # Python-unittest-Suite für Schema, GoBD-Kette & Idempotenz
│       └── test_orchestrator_db.py     # Python-unittest-Suite für Datenbank 3 (orchestrator.db)
├── wiki/                               # Autarkes Python / Django-Testwiki (ohne C#-/ERP-Abhängigkeit)
│   ├── data/
│   │   └── wiki.db                     # DB 2: SQLite-Wiki-Testdatenbank (Prozessanleitungen)
│   ├── media/screenshots/              # Beispiel-PNGs für die in wiki.db verlinkten Prozess-Screenshots
│   ├── knowledge/                      # Django-App (Models, Migrations, Admin-Panel & Headless-JSON-Views)
│   ├── scripts/
│   │   ├── create_wiki_db.py           # Deterministischer Zero-Dependency-Generator für wiki.db
│   │   └── generate_sample_screenshots.py # Zero-Dependency-PNG-Generator
│   ├── tests/
│   │   └── test_wiki_db.py             # Python-unittest-Suite für Wiki-Schema, PNGs & Beispieldaten
│   ├── wiki_project/                   # Django-Settings, URLs & WSGI
│   ├── manage.py                       # Django-CLI
│   └── requirements.txt                # Whitelist-Pakete (django, pillow, pytest, pytest-django)
├── frontend/                           # Entkoppelte Zero-CDN Web-Konsole (A2A / SSE / REST + Demo-Modus)
│   ├── index.html                      # Chat, Workflow-Builder, Custom-Tool-Builder, Freigaben & ERP-Adapter
│   ├── styles.css                      # Eigenständiges Dark-Theme-CSS (ohne CDN)
│   ├── app.js                          # SSE-/A2A-/REST-Client ohne eval/innerHTML
│   └── tests/test_frontend_structure.py# Zero-CDN- und DOM-Sicherheits-Tests
├── docs/                               # Projektdokumentation, Testberichte & Projekt-Journal
│   ├── TECHNICAL_DOCS.md               # Technische Architektur-Doku & Mermaid-UML-Diagramme
│   ├── USER_GUIDE.md                   # Endbenutzer-Handbuch (Markdown + Mermaid)
│   ├── user_guide.html                 # Autarkes Zero-CDN Endbenutzer-Handbuch (Inline-SVG)
│   ├── UI_PREVIEW.md                   # Detaillierte Screen-Übersicht der Web-Konsole
│   ├── img/                            # High-Res Screenshots der Web-Konsole (docs/img/*.png)
│   ├── JOURNAL.md                      # Chronologisches Entwicklungs- & Entscheidungsprotokoll
│   ├── unit_test_report.md             # Unit-Testbericht
│   ├── e2e_test_report.md              # End-to-End-Systemtestbericht
│   ├── security_audit_report.md        # SAST-, Dependency-, Supply-Chain- & Prompt-Security-Audit
│   ├── harness_audit_report.md         # AI Agent Harness Audit-Bericht (Stufe 1 & 2)
│   └── ui_test_report.md               # UI- & Kritische UX-Begutachtung
├── .agents/skills/                     # 15 Antigravity-Skills inkl. check_harness.py & check_downloads.py
├── AGENTS.md                           # Verbindlicher Projekt-Harness, Tech-Stack-Whitelist & Konventionen
└── .gitignore                          # Git-Regeln
```

---

## Projektstatus (4-Phasen-Fahrplan)

| Phase | Umfang | Status |
| :--- | :--- | :--- |
| **Phase 1** | **Mock-ERP (`core/`):** 16 GoBD-konforme Tabellen inklusive EF-Core-Modell, Seeder, SQLite-Testdatenbank `core/data/mock_erp.db`, Mahnstufe 3, Stornobelegen und Indirect-Prompt-Injection-Testnotiz. | ✅ **Umgesetzt** |
| **Phase 2** | **MCP-Hub, ERP-Adapter & Orchestrator (`core/`):** `ConnectionFactory` (`IDataProtector`), `AgentSuite.McpServer` (Lese-/Schreib-Tools & externe MCP-Registry), `AgentSuite.Orchestrator` (DB 3 `orchestrator.db`, Semantic Kernel + OllamaSharp, deterministischer JSON-Workflow-Runner) sowie A2A-/SSE-Endpunkte. | ✅ **Umgesetzt** *(Online .NET-Build offen)* |
| **Phase 3** | **Autarkes Django-Testwiki (`wiki/`):** Django-App mit Migration `0001_initial`, Admin-Panel, Headless-JSON-API, 4 Beispiel-PNGs, `wiki/data/wiki.db` und Read-Only `WikiDbContext`. | ✅ **Umgesetzt** |
| **Phase 4** | **Runtime-Cybersecurity-Harness (`AgentSuite.Security`):** `IFunctionInvocationFilter`, Human-in-the-Loop-Freigaben (`ApprovalPolicyService`), `<untrusted_data>`-Isolierung, `SsrfGuard` & `RedTeamEvalRunner`. | ✅ **Umgesetzt** |
| **UI** | **Entkoppeltes Frontend (`frontend/`):** Zero-CDN Web-Konsole mit SSE-Chat, A2A-Dispatch, **n8n-artigem Node-Graph Workflow-Builder** (Drag & Drop, SVG-Kanten, `IF`-Verzweigungen), Custom-Tool-Builder, Freigabe-Center & Offline-Demo-Modus. | ✅ **Umgesetzt** |

---

## UI-Vorschau (Screenshots)

| Multi-Agenten-Chat (SSE) | n8n-Workflow-Builder + Bibliothek | Node-Bibliothek (Admin) | Freigaben & Security-Harness |
| :---: | :---: | :---: | :---: |
| <img src="docs/img/01_chat_sse.png" width="210" alt="Multi-Agenten-Chat" /> | <img src="docs/img/02_n8n_workflow_shoes.png" width="210" alt="n8n-Workflow-Builder" /> | <img src="docs/img/06_node_library.png" width="210" alt="Node-Bibliothek" /> | <img src="docs/img/04_security_approvals.png" width="210" alt="Freigaben und Security-Harness" /> |

Ausführliche Beschreibungen zu allen 6 Screens findest du in [`docs/UI_PREVIEW.md`](docs/UI_PREVIEW.md).

---

## Schnellstart & Verifikation

### 1. Alle 3 SQLite-Datenbanken & Beispiel-Screenshots erzeugen und testen (Zero-Dependency)
```bash
python3 core/scripts/create_mock_erp_db.py
python3 core/scripts/create_orchestrator_db.py
python3 wiki/scripts/create_wiki_db.py
python3 wiki/scripts/generate_sample_screenshots.py

python3 -m unittest discover -s core/tests -p "test_*.py" -v
python3 -m unittest discover -s wiki/tests -p "test_*.py" -v
python3 -m unittest discover -s frontend/tests -p "test_*.py" -v
```

### 2. Frontend lokal starten (entkoppelt)
```bash
python3 -m http.server 5500 --directory frontend
```

### 3. C# / .NET 10 Solution bauen & testen *(Umgebung mit NuGet-Zugang)*
```bash
cd core
dotnet restore
dotnet build
dotnet test
dotnet run --project src/AgentSuite.McpServer
```

### 4. Harness- & Security-Scanner ausführen
```bash
python3 .agents/skills/harness-audit/scripts/check_harness.py
python3 .agents/skills/security-audit/scripts/check_downloads.py .
```

---

## Lizenz & Konventionen
- **Lizenz:** MIT-Lizenz
- **Richtlinien:** Alle verbindlichen Architektur-, Whitelist- und Code-Konventionen (`sBuffy` / `iBuffy`, englische Bezeichner, deutsche *Warum*-Kommentare, strikte Bibliotheks-Whitelist ohne Dapper sowie kontinuierliche MIT-Lizenzprüfung) sind in [`AGENTS.md`](AGENTS.md) definiert.
