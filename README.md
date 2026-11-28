# `agent-suite` – Multi-Agenten- & Unternehmens-Assistenzplattform

> Modulare, lokal und hybrid lauffähige Multi-Agenten-Assistenzplattform auf Basis von **C# (.NET 10)**, **Microsoft Semantic Kernel**, **Ollama** und offenen Standards (**MCP**, **A2A/SSE**). Zum Entwickeln und Testen nutzt sie eine **GoBD-konforme ERP-Testdatenbank samt Dummy-Daten**, ein entkoppeltes **Django-Testwiki mit Beispieldaten** sowie ein integriertes **Runtime-Cybersecurity-Harness**.

---

## Architektur & Strikte Entkopplung (Monorepo)

```text
agent-suite/
├── core/                               # C# / .NET 10 Solution (AgentSuite.slnx)
│   ├── data/
│   │   ├── mock_erp.db                 # Vorgenerierte 16-Tabellen-SQLite-ERP-Testdatenbank (Dummy-Daten)
│   │   └── orchestrator.db             # Vorgenerierte Orchestrator-/Workflow-/Persona-SQLite-DB (DB 3)
│   ├── scripts/
│   │   ├── create_mock_erp_db.py       # Deterministischer Zero-Dependency-Generator für mock_erp.db
│   │   └── create_orchestrator_db.py   # Deterministischer Zero-Dependency-Generator für orchestrator.db
│   ├── src/
│   │   ├── AgentSuite.ErpMock/         # EF Core 10 Datenmodell (16 GoBD-Tabellen), ErpDbContext & ErpDbSeeder
│   │   ├── AgentSuite.ErpAdapter/      # ConnectionFactory (aeins/PostgreSQL/MSSQL/SQLite) mit IDataProtector
│   │   ├── AgentSuite.WikiReader/      # Schreibgeschützter EF-Core-Lesekontext (WikiDbContext) auf wiki.db
│   │   ├── AgentSuite.Security/        # Runtime-Harness (IFunctionInvocationFilter, <untrusted_data>, SsrfGuard)
│   │   ├── AgentSuite.Orchestrator/    # OrchestratorDbContext (DB 3), Semantic Kernel + OllamaSharp, JSON-Workflows
│   │   └── AgentSuite.McpServer/       # Offizieller MCP-Server (ERP- & Wiki-Tools) + ExternalMcpClientRegistry
│   └── tests/
│       ├── AgentSuite.ErpMock.Tests/   # xUnit-Tests für ErpDbContext & ErpDbSeeder
│       ├── AgentSuite.WikiReader.Tests/# xUnit-Tests für Read-Only-Erzwingung im WikiDbContext
│       ├── AgentSuite.Phase2.Tests/    # xUnit-Tests für ConnectionFactory, Security, Workflows & DB 3
│       ├── test_mock_erp_db.py         # Python-unittest-Suite für Schema, GoBD-Kette & Idempotenz
│       └── test_orchestrator_db.py     # Python-unittest-Suite für Datenbank 3 (orchestrator.db)
├── wiki/                               # Autarkes Python / Django-Testwiki (ohne C#-/ERP-Abhängigkeit)
│   ├── data/
│   │   └── wiki.db                     # Vorgenerierte SQLite-Wiki-Testdatenbank (Prozessanleitungen)
│   ├── knowledge/                      # Django-App (WikiArticle, ArticleScreenshot, Admin-Panel)
│   ├── scripts/
│   │   └── create_wiki_db.py           # Deterministischer Zero-Dependency-Generator für wiki.db
│   ├── tests/
│   │   └── test_wiki_db.py             # Python-unittest-Suite für Wiki-Schema & Beispieldaten
│   ├── wiki_project/                   # Django-Settings, URLs & WSGI
│   ├── manage.py                       # Django-CLI
│   └── requirements.txt                # Whitelist-Pakete (django, pillow, pytest, pytest-django)
├── docs/                               # Projektdokumentation, Testberichte & Projekt-Journal
│   ├── JOURNAL.md                      # Chronologisches Entwicklungs- & Entscheidungsprotokoll
│   └── unit_test_report.md             # Testbericht für die Mock-ERP-Datenbank
├── .agents/
│   └── skills/                         # 15 Antigravity-Skills inkl. check_harness.py & check_downloads.py
├── AGENTS.md                           # Verbindlicher Projekt-Harness, Tech-Stack-Whitelist & Konventionen
└── .gitignore                          # Git-Regeln (inkl. !core/data/mock_erp.db für die Test-DB)
```

---

## Aktueller Projektstatus & 4-Phasen-Fahrplan

| Phase | Umfang | Status |
| :--- | :--- | :--- |
| **Phase 1** | **Mock-ERP (`core/`):** 16 GoBD-konforme Tabellen (`Customers`, `CustomerAddresses`, `Products`, `CustomerPriceLists`, `Orders`, `OrderItems`, `DeliveryNotes`, `DeliveryNoteItems`, `Invoices`, `InvoiceItems`, `CancellationInvoices`, `CreditNotes`, `CreditNoteItems`, `CancellationCreditNotes`, `Payments`, `CustomerNotes`) inkl. EF-Core-Modell, Seeder, SQLite-Testdatenbank `core/data/mock_erp.db` und Indirect-Prompt-Injection-Testnotiz. | ✅ **Umgesetzt** |
| **Phase 2** | **MCP-Hub & C#-Orchestrator (`core/`):** `AgentSuite.ErpAdapter` (`ConnectionFactory` mit `IDataProtector`), `AgentSuite.McpServer` & externe MCP-Registry, `AgentSuite.Orchestrator` (Datenbank 3 `orchestrator.db`, Semantic Kernel + OllamaSharp, Rollen-Whitelisting, deterministischer JSON-Workflow-Runner). | ✅ **Grundgerüst umgesetzt** *(Online-Build offen)* |
| **Phase 3** | **Autarkes Django-Testwiki (`wiki/`):** Redaktionelles Prozess-Wiki (`WikiArticle`, `ArticleScreenshot`) samt Admin-UI, vorgenerierter Testdatenbank `wiki/data/wiki.db` und schreibgeschützter EF-Core-Leseschnittstelle (`WikiDbContext`) in `AgentSuite.WikiReader`. | ✅ **Umgesetzt** |
| **Phase 4** | **Runtime-Cybersecurity-Harness (`AgentSuite.Security`):** `IFunctionInvocationFilter` als Türsteher, Human-in-the-Loop-Freigaben, `<untrusted_data>`-Isolierung, SSRF-Validierung (`SsrfGuard`) & Red-Teaming-Evals. | ✅ **Kern-Filter umgesetzt** *(Red-Teaming-Evals offen)* |

---

## Schnellstart & Verifikation

### 1. Mock-ERP, Wiki & Orchestrator SQLite-Datenbanken erzeugen & testen (Zero-Dependency)
```bash
# Alle 3 SQLite-Datenbanken idempotent neu erzeugen / prüfen:
python3 core/scripts/create_mock_erp_db.py
python3 core/scripts/create_orchestrator_db.py
python3 wiki/scripts/create_wiki_db.py

# Schema-, GoBD-Ketten-, Mahnstufen-, Orchestrator- und Wiki-/Prompt-Injection-Testdaten verifizieren:
python3 -m unittest discover -s core/tests -p "test_*.py" -v
python3 -m unittest discover -s wiki/tests -p "test_*.py" -v
```

### 2. C# / .NET 10 Solution bauen & testen *(Umgebung mit NuGet-Zugang)*
```bash
cd core
dotnet restore
dotnet build
dotnet test
```

### 3. Harness- & Security-Scanner ausführen
```bash
python3 .agents/skills/harness-audit/scripts/check_harness.py
python3 .agents/skills/security-audit/scripts/check_downloads.py .
```

---

## Lizenz & Konventionen
- **Lizenz:** MIT-Lizenz
- **Richtlinien:** Alle verbindlichen Architektur-, Whitelist- und Code-Konventionen (`sBuffy` / `iBuffy`, englische Bezeichner, deutsche *Warum*-Kommentare, strikte Bibliotheks-Whitelist ohne Dapper) sind in [`AGENTS.md`](AGENTS.md) definiert.
