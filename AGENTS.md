# agent-suite Projekt-Harness & Entwicklungsrichtlinien

Diese Anweisungen gelten verbindlich für das gesamte Repository **`agent-suite`**.

## 1. Projektziel, Architektur & Entwicklungs-Fahrplan
- **Projektziel:** Modulare, lokal und hybrid lauffähige Multi-Agenten- und Unternehmens-Assistenzplattform (`agent-suite`) zur Automatisierung von Geschäftsprozessen, Wissensmanagement und ERP-Anbindungen (*aeins* etc.) auf Basis offener Standards (MCP, A2A/SSE), Microsoft Semantic Kernel und flexibler LLM-Inferenz (lokales Ollama sowie Cloud-APIs wie Claude/OpenAI).
- **Architektur & Strikte Entkopplung (Monorepo):**
  1. **Core Backend & MCP-Hub (`core/`):** Autarke **C# (.NET 10 Solution)** mit klarer Trennung in eigene Projekte:
     - `AgentSuite.ErpMock` / `AgentSuite.ErpAdapter`: Komplexes 16-Tabellen-Mock-ERP (Entity Framework Core, Code-First) sowie dynamischer Controlstring-Builder (`ConnectionFactory`) für externe ERP-Systeme (*aeins*, PostgreSQL, MSSQL) mit verschlüsselter Credential-Verwaltung (`IDataProtector`).
     - `AgentSuite.McpServer` & MCP-Clients: Eigene MCP-Werkzeuge (ERP-Abfragen, Wiki-Suche, Workflow-Ausführung) sowie Einbindung externer Drittanbieter-MCP-Server (`tools/list`).
     - `AgentSuite.Orchestrator`: Multi-Agenten-Host (Microsoft Semantic Kernel + OllamaSharp), logische Agenten-Personas (z. B. *Fibi* Buchhaltung, *Klaus Werner* Allrounder) mit strikter Tool-Whitelisting-Filterung pro Rolle, deterministischer JSON-Workflow-Runner und Custom-Tool-Builder.
     - `AgentSuite.Security`: Runtime-Cybersecurity-Harness (`IFunctionInvocationFilter` als Türsteher, Human-in-the-Loop-Freigaben für Schreib-/Finanzaktionen, `<untrusted_data>`-Kapselung gegen Indirect Prompt Injections aus Wiki/Notizen, SSRF-Schutz).
  2. **Wiki-Modul (`wiki/`):** Autarke **Python / Django-Webanwendung** mit SQLite/PostgreSQL-Datenbank zur redaktionellen Pflege von Prozessanleitungen (`WikiArticle`) und Screenshots (`ArticleScreenshot` mit `ImageField`) über das Django-Admin-Panel. Hat null Code-Abhängigkeiten zu C# oder dem ERP. C# liest die Wiki-Datenbank schreibgeschützt über einen eigenen EF-Core-`WikiDbContext` aus.
  3. **Frontend & Schnittstellen:** Entkoppeltes Web-/Client-Interface (kommuniziert über A2A / SSE / WebSockets mit dem C#-Orchestrator) inklusive visuellem Workflow- & Custom-Tool-Builder.

- **Verbindlicher 4-Phasen-Fahrplan:**
  - **Phase 1 (Aktuell):** Aufbau des komplexen Mock-ERPs in `core/` (C# / .NET 10, Entity Framework Core, Code-First, Seeder) mit vollständiger GoBD-Belegkette über 16 Tabellen:
    1. *Stammdaten:* `Customers`, `CustomerAddresses`, `Products`, `CustomerPriceLists`
    2. *Verkauf & Logistik:* `Orders`, `OrderItems`, `DeliveryNotes`, `DeliveryNoteItems`
    3. *Fakturierung, Stornos & Gutschriften (GoBD):* `Invoices`, `InvoiceItems`, `CancellationInvoices`, `CreditNotes`, `CreditNoteItems`, `CancellationCreditNotes`
    4. *Zahlungsverkehr & CRM:* `Payments`, `CustomerNotes` (inkl. Testdaten für spätere Prompt-Injection-Szenarien)
  - **Phase 2:** MCP-Server & C#-Core (Semantic Kernel, OllamaSharp, Tool-Calling, Controlstring-Builder, deterministischer JSON-Workflow-Runner & externe MCP-Client-Anbindung).
  - **Phase 3:** Autarkes Django-Wiki (`wiki/`) samt Admin-UI, Bild-Uploads und schreibgeschützter EF-Core-Leseschnittstelle (`WikiDbContext`) in C#.
  - **Phase 4:** Cybersecurity-Harness (Runtime-`IFunctionInvocationFilter`, `<untrusted_data>`-Isolierung, Human-in-the-Loop-Policies, SSRF-Validierung & Red-Teaming-Evals).
- **Lizenz:** MIT-Lizenz.

---

## 2. Arbeitsweise & Umsetzungsprinzipien
- **Direkte, produktionsreife Umsetzung:** Arbeite zielorientiert, sauber strukturiert und ohne unnötige Umschweife.
- **Modularität & Entkopplung:** Halte Systemgrenzen strikt ein. Das Wiki darf keinerlei Referenzen auf C# oder das ERP enthalten; der C#-Core greift ausschließlich über definierte Schnittstellen (EF Core Read-Only Context, MCP, REST/SSE) auf Datenquellen zu.
- **Qualität & Verifikation:** Jedes abgeschlossene Feature wird durch Kompilierung (`dotnet build`), automatisierte Tests (`dotnet test` / `pytest`) und unsere Skills (`.agents/skills/security-audit`, `test-core`) abgesichert.

---

## 3. Bibliotheken & Abhängigkeiten (Strikte Whitelist)

Alle nicht explizit aufgelisteten Drittanbieter-Bibliotheken sind **verboten** und erfordern vorab eine technische Begründung und Freigabe. Dapper wird in diesem Projekt **nicht** verwendet (ausschließlich Entity Framework Core).
- **Kontinuierliche Lizenzprüfung (MIT-Kompatibilität):** Jedes Mal, wenn eine neue Bibliothek vorgeschlagen oder eingebunden wird, muss zwingend vorab ihre Lizenz geprüft und dokumentiert werden (Kompatibilität mit der **MIT-Lizenz** dieses Repositories; Copyleft-Lizenzen wie GPL/AGPL sind unzulässig).

### A. Standardbibliotheken (Uneingeschränkt erlaubt)
- **C# / .NET:** Alle Standard-Namespaces (`System.*`, `System.Text.Json`, `System.Net.Http`, `System.Data`, `System.ComponentModel`, `System.ComponentModel.DataAnnotations` etc.).
- **Python:** Alle Module der Python-Standardbibliothek (`json`, `os`, `sys`, `pathlib`, `typing`, `math`, `time`, `sqlite3`, `datetime` etc.).

### B. Freigegebene C# / .NET NuGet-Pakete (`core/`)
- `Microsoft.SemanticKernel` (Agenten-Orchestrierung, Tool-Calling, Plugins, `IFunctionInvocationFilter`)
- `ModelContextProtocol.AspNetCore` (Offizielles MCP-Server- und Client-SDK für .NET)
- `OllamaSharp` (Lokale LLM-Inferenzanbindung an Ollama)
- `Microsoft.EntityFrameworkCore` (Primäres ORM für Mock-ERP, Workflows & Wiki-Lesemodell)
- `Microsoft.EntityFrameworkCore.Sqlite` (SQLite-Provider für lokale Entwicklung & Wiki-DB)
- `Microsoft.EntityFrameworkCore.SqlServer` (Optionaler ERP-Provider für MSSQL)
- `Npgsql.EntityFrameworkCore.PostgreSQL` (Optionaler ERP-Provider für PostgreSQL)
- `Microsoft.EntityFrameworkCore.Design` & `Microsoft.EntityFrameworkCore.Tools` (EF-Core-Migrationen)
- `Microsoft.AspNetCore.DataProtection` (Verschlüsselung von DB-Passwörtern, API-Keys & Controlstrings)
- `Microsoft.AspNetCore.OpenApi` (Minimal APIs & Schnittstellendokumentation)
- `xunit` (Unit- & Integrationstests)

### C. Freigegebene Python- / Django-Bibliotheken (`wiki/`)
- `django` (Webframework, ORM, Admin-Panel, Authentifizierung)
- `django-ninja` oder `djangorestframework` (Optionale Headless REST-API für das Wiki)
- `pillow` (Bildverarbeitung für `ImageField`-Screenshots in Wiki-Artikeln)
- `mcp[cli]` (FastMCP für optionale Python-MCP-Prototypen)
- `pydantic` (Daten- und Schema-Validierung)
- `pytest` & `pytest-django` (Headless Testing)

---

## 4. Code-Standards & Namenskonventionen
- **Sprache für Bezeichner:** Variablen-, Methoden-, Klassen-, Eigenschafts-, Tabellen- und Dateinamen strikt auf **Englisch**.
- **Kommentare:** Alle Code-Kommentare ausschließlich auf **Deutsch** (prägnant, fachlich begründet, erklärend für Architektur und Geschäftslogik; keine trivialen Syntax-Kommentare).
- **Typisierte Puffer- & Zählvariablen (Verbindlich):**
  - Temporäre Zwischenspeicher und Schleifenzähler müssen zwingend typisiert benannt werden:
    - String-Puffer: `sBuffy` (oder `sBuffer...`)
    - Integer-Puffer / Zähler: `iBuffy` (oder `iBuffer...`)
- **Clean Code & Sicherheit:**
  - Single Responsibility, typsichere LINQ-/EF-Core-Abfragen (kein unparametrisiertes Raw-SQL).
  - Keine dynamische Code-Ausführung (`eval`, unsichere Reflection) für benutzerdefinierte Workflows.
  - Sensible Verbindungsdaten und Controlstrings dürfen niemals im Klartext geloggt oder an das LLM übergeben werden.

---

## 5. Arbeitsweise & Projekt-Journal (`docs/JOURNAL.md`)
- **Session-Start (Pflicht):** Lies zu Beginn jeder Sitzung zuerst `AGENTS.md` und `docs/JOURNAL.md`.
- **Zyklus:** Planen $\rightarrow$ Umsetzen $\rightarrow$ Verifizieren (`build`/`test`/`security-audit`) $\rightarrow$ Dokumentieren.
- **Dokumentation:** Nach Abschluss logischer Arbeitsschritte wird `docs/JOURNAL.md` chronologisch (neueste Einträge oben) aktualisiert.

---

## 6. Workspace-Richtlinie
- Alle Artefakte, Pläne und Dokumente gehören ausschließlich in dieses Arbeitsverzeichnis (`agent-suite`), niemals in globale Systemverzeichnisse
