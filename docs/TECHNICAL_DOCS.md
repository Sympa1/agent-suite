# Technische Architektur- & Entwickler-Dokumentation (`agent-suite`)

> **Zielgruppe:** Software-Architekten, Backend-/Frontend-Entwickler und Security-Auditoren.  
> **Konventionen:** Englische Code-Bezeichner, fachlich begründete deutsche *Warum*-Kommentare, typisierte Puffer `sBuffy` / `iBuffy`, ausschließlich Entity Framework Core (kein Dapper).

---

## 1. System- & Schichtenarchitektur (Strikte 3-Datenbanken-Entkopplung)

Das Monorepo trennt Geschäftsdaten (**Mock-ERP**), redaktionelles Wissen (**Django-Wiki**) und Laufzeit-Orchestrierung (**Orchestrator**) physisch und logisch in drei separate SQLite-Datenbanken und eigenständige Projekte:

```mermaid
flowchart TD
    subgraph UI["Entkoppeltes Frontend (frontend/)"]
        WebUI["Zero-CDN Web-Konsole<br/>(A2A / SSE / Workflow- & Tool-Builder)"]
    end

    subgraph Core["C# / .NET 10 Core (core/src/)"]
        Api["AgentSuite.McpServer<br/>(/mcp, /a2a, /api/chat/stream)"]
        Orch["AgentSuite.Orchestrator<br/>(Semantic Kernel + OllamaSharp + JSON-Workflows)"]
        Sec["AgentSuite.Security<br/>(IFunctionInvocationFilter, UntrustedData, SsrfGuard)"]
        Adapter["AgentSuite.ErpAdapter<br/>(ConnectionFactory + IDataProtector)"]
        ErpCtx["AgentSuite.ErpMock<br/>(ErpDbContext – 16 GoBD-Tabellen)"]
        WikiCtx["AgentSuite.WikiReader<br/>(WikiDbContext – Read-Only)"]
    end

    subgraph WikiApp["Autarkes Django-Wiki (wiki/)"]
        Django["Django Admin & Headless JSON API<br/>(/admin/, /api/articles/)"]
    end

    subgraph Storage["3 Getrennte SQLite-Datenbanken"]
        Db1[("DB 1: mock_erp.db")]
        Db2[("DB 2: wiki.db")]
        Db3[("DB 3: orchestrator.db")]
    end

    WebUI -->|"SSE / A2A / REST"| Api
    Api --> Orch
    Api --> Sec
    Api --> ErpCtx
    Api --> WikiCtx
    Orch --> Adapter
    Adapter --> ErpCtx
    Orch --> Db3
    ErpCtx --> Db1
    WikiCtx -->|"Read-Only (NoTracking)"| Db2
    Django -->|"Redaktionell (Read/Write)"| Db2
```

---

## 2. Datenmodell: 3-Datenbanken-Übersicht (ER-Diagramm)

### 2.1 GoBD-Belegkette in `mock_erp.db` (Auszug Kernbeziehungen)

```mermaid
erDiagram
    Customers ||--o{ CustomerAddresses : "besitzt"
    Customers ||--o{ Orders : "erteilt"
    Orders ||--o{ OrderItems : "enthält"
    Orders ||--o{ DeliveryNotes : "wird_geliefert_via"
    DeliveryNotes ||--o{ DeliveryNoteItems : "positioniert"
    Invoices ||--o| CancellationInvoices : "GoBD_Storno"
    Invoices ||--o{ CreditNotes : "Gutschrift_zu"
    CreditNotes ||--o| CancellationCreditNotes : "GoBD_Gegenstorno"
    Customers ||--o{ Payments : "zahlt"
    Customers ||--o{ CustomerNotes : "CRM_untrusted"
```

### 2.2 Trennung nach Projekten

| Datenbank | Pfad | Eigentümer (Write) | Leser (Read-Only) | Zweck |
| :--- | :--- | :--- | :--- | :--- |
| **DB 1: Mock-ERP** | `core/data/mock_erp.db` | `ErpDbContext` / `ErpWriteMcpTools` | `ErpMcpTools` | 16 GoBD-Tabellen inkl. Mahnstufe 3 & Prompt-Injection-Notiz (`KD-10005`) |
| **DB 2: Test-Wiki** | `wiki/data/wiki.db` | Django (`wiki/knowledge`) | `WikiDbContext` (`SaveChanges` gesperrt) | Prozessanleitungen (`WikiArticle`) & Screenshots (`ArticleScreenshot`) |
| **DB 3: Orchestrator** | `core/data/orchestrator.db` | `OrchestratorDbContext` | `AgentSuiteApiEndpoints` | Verschlüsselte ERP-Profile, Personas, Workflows, Custom Tools, Audit-Logs |

---

## 3. Laufzeitverhalten & Sicherheits-Pipeline (Sequenzdiagramm)

Jeder Agenten-Funktionsaufruf durchläuft den `AgentSafetyFunctionFilter` (`IFunctionInvocationFilter`), bevor Daten gelesen oder mutiert werden. Fremde Texte werden über `UntrustedDataIsolator` gekapselt (Puffer `sBuffy` und Zähler `iBuffy`).

```mermaid
sequenceDiagram
    autonumber
    actor User as Bediener / Frontend
    participant API as AgentSuiteApiEndpoints
    participant Filter as AgentSafetyFunctionFilter
    participant Approval as ApprovalPolicyService
    participant Tool as ErpMcpTools / ErpWriteMcpTools
    participant Isolator as UntrustedDataIsolator

    User->>API: POST /api/chat/stream (Persona + Nachricht)
    API->>Filter: Invoke Tool (z. B. Erp.GetCustomerSummary)
    alt Tool nicht in Persona-Whitelist
        Filter-->>API: UnauthorizedAccessException + AuditLog
    else Tool erfordert Human-in-the-Loop
        Filter->>Approval: ApprovalCallback prüfen
        alt Nicht freigegeben
            Filter-->>API: OperationCanceledException + AuditLog
        else Freigegeben
            Filter->>Tool: Ausführen
        end
    else Lese-Tool freigegeben
        Filter->>Tool: Ausführen
        Tool->>Isolator: Wrap("CustomerNote:...", sBuffyNote)
        Isolator-->>Tool: "<untrusted_data>...</untrusted_data>"
        Tool-->>API: JSON-Antwort (gekapselt)
    end
    API-->>User: SSE Chunk Stream (event: chunk / done)
```

---

## 4. Zustandsautomat: Human-in-the-Loop & GoBD-Belegstatus

```mermaid
stateDiagram-v2
    [*] --> Pending: Schreib-Tool angefordert
    Pending --> Approved: Operator-Freigabe (X-AgentSuite-Operator-Key)
    Pending --> Rejected: Operator-Ablehnung
    Approved --> Executed: GoBD-Beleg erzeugt (z. B. ST-RE-2026-...)
    Rejected --> [*]: Audit-Log Eintrag (Allowed=false)
    Executed --> [*]
```

---

## 5. API- & Schnittstellen-Übersicht (`AgentSuite.McpServer` & `wiki/`)

| Schnittstelle | Methode & Pfad | Funktion & Sicherheitsmaßnahme |
| :--- | :--- | :--- |
| **MCP Endpoint** | `POST /mcp` | Offizieller MCP-Server (`Erp.*`, `Wiki.*`) über `ModelContextProtocol.AspNetCore` |
| **A2A Agent Card** | `GET /.well-known/agent.json` | Liefert aktive Personas und Protokoll-Fähigkeiten (`streaming`, `humanInTheLoop`, `mcp`) |
| **A2A Task** | `POST /a2a` | Synchroner Task-Dispatch mit 4.000-Zeichen-Limit und Audit-Protokollierung |
| **SSE-Chat** | `POST /api/chat/stream` | Server-Sent Events (`meta`, `chunk`, `done`, `error`) über `AgentChatService` (Semantic Kernel + Ollama bei `UseLiveLlm=true`, sonst deterministischer Safe-Fallback) |
| **Workflow-Runner** | `POST /api/workflows/{key}/run` | Deterministische Ausführung linearer Schrittlisten **und** n8n-artiger Node-Graphen (`trigger`, `sql_query` via `SafeSqlQueryValidator`, `ai_step`, `action`, `condition`, `approval`, `output`, Variablenweitergabe `{{nodeId.feld}}`/`{{prev.output}}` & Zyklusschutz bis 50 Schritte, ohne `eval`/Reflection) |
| **Node-Bibliothek** | `GET/POST/PUT/DELETE /api/node-library` | Zentrale CRUD-Verwaltung gruppierter, wiederverwendbarer `WorkflowNodeTemplates` (mit `SafeSqlQueryValidator` bei `sql_query`-Vorlagen) |
| **Freigaben** | `POST /api/approvals/{id}/decision` | Operator-Freigabe geschützt über `X-AgentSuite-Operator-Key` (`FixedTimeEquals`) |
| **ERP-Profile** | `POST /api/erp-profiles` | Verschlüsselung via `IDataProtector` + `ConnectionFactory.MaskForAudit` |
| **Red-Teaming** | `GET /api/security/redteam` | Führt `RedTeamEvalRunner.RunStandardSuite()` (`RT-01` bis `RT-03`) aus |
| **Django Wiki API** | `GET /api/articles/` & `/api/articles/<slug>/` | Schreibgeschützte Headless-JSON-Auslieferung veröffentlichter Wiki-Artikel |
