# `agent-suite` – Multi-Agenten- & Unternehmens-Assistenzplattform

> Modulare, lokal und hybrid lauffähige Multi-Agenten-Assistenzplattform auf Basis von **C# (.NET 10)**, **Microsoft Semantic Kernel**, **Ollama** und offenen Standards (**MCP**, **A2A/SSE**). Zum Entwickeln und Testen nutzt sie eine **GoBD-konforme ERP-Testdatenbank samt Dummy-Daten**, ein entkoppeltes **Django-Testwiki mit Beispieldaten** sowie ein integriertes **Runtime-Cybersecurity-Harness**.

---

## Architektur & Strikte Entkopplung (Monorepo)

```text
agent-suite/
├── core/                               # C# / .NET 10 Solution (AgentSuite.slnx)
│   ├── data/
│   │   └── mock_erp.db                 # Vorgenerierte 16-Tabellen-SQLite-ERP-Testdatenbank (Dummy-Daten)
│   ├── scripts/
│   │   └── create_mock_erp_db.py       # Deterministischer Zero-Dependency-Generator für mock_erp.db
│   ├── src/
│   │   └── AgentSuite.ErpMock/         # EF Core 10 Datenmodell (16 GoBD-Tabellen), ErpDbContext & ErpDbSeeder
│   └── tests/
│       ├── AgentSuite.ErpMock.Tests/   # xUnit-Tests für ErpDbContext & ErpDbSeeder
│       └── test_mock_erp_db.py         # Python-unittest-Suite für Schema, GoBD-Kette & Idempotenz
├── wiki/                               # Autarkes Python / Django-Testwiki (Phase 3, ohne C#-/ERP-Abhängigkeit)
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
| **Phase 2** | **MCP-Hub & C#-Orchestrator (`core/`):** `AgentSuite.ErpAdapter` (`ConnectionFactory` mit `IDataProtector`), `AgentSuite.McpServer` & externe MCP-Clients, `AgentSuite.Orchestrator` (Semantic Kernel + OllamaSharp, Rollen-Whitelisting, deterministischer JSON-Workflow-Runner). | ⏳ **Geplant** |
| **Phase 3** | **Autarkes Django-Testwiki (`wiki/`):** Redaktionelles Prozess-Wiki (`WikiArticle`, `ArticleScreenshot`) samt Admin-UI und schreibgeschützter EF-Core-Leseschnittstelle (`WikiDbContext`) in C#. | ⏳ **Geplant** |
| **Phase 4** | **Runtime-Cybersecurity-Harness (`AgentSuite.Security`):** `IFunctionInvocationFilter` als Türsteher, Human-in-the-Loop-Freigaben, `<untrusted_data>`-Isolierung, SSRF-Validierung & Red-Teaming-Evals. | ⏳ **Geplant** |

---

## Schnellstart & Verifikation

### 1. Mock-ERP SQLite-Testdatenbank erzeugen & testen (Zero-Dependency)
```bash
# SQLite-Testdatenbank core/data/mock_erp.db idempotent neu erzeugen / prüfen:
python3 core/scripts/create_mock_erp_db.py

# Schema-, GoBD-Ketten-, Mahnstufen- und Prompt-Injection-Testdaten verifizieren:
python3 -m unittest discover -s core/tests -p "test_*.py" -v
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
