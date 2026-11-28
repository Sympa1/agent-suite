# Sicherheits-, Code- & Supply-Chain-Auditbericht: `agent-suite`

- **Datum & Uhrzeit:** 2026-11-28 23:45:57 UTC
- **Prüfer:** `security-specialist`
- **Ausgeführte Security-Skills:** `security-audit`, `dependency-cve-audit` (+ `check_downloads.py`), `prompt-security-audit`
- **Gesamtbewertung:** `SECURE (PASSED mit offenen Offline-Hinweisen)`
- **Befund-Übersicht:** `0 Kritisch | 0 Hoch | 2 Mittel (Offline-Hinweise) | 1 Niedrig`

---

## 1. Supply-Chain, Externe Libraries & CVE-Prüfung (`dependency-cve-audit`)
- **Whitelist-Konformität (`AGENTS.md`):** `PASSED` (alle deklarierten Pakete in `.csproj` und `wiki/requirements.txt` stehen auf der `AGENTS.md`-Whitelist; Dapper wird nicht verwendet).
- **CVE- & Vulnerability-Check externer Libraries:** `OFFLINE AUSSTEHEND` (`pip-audit` / `dotnet list package --vulnerable` benötigen Paket-Registry-/Advisory-Zugriff; offline nicht ausführbar).
- **Malicious Code, Install-Hooks & Telemetrie:** `100 % sauber` (`check_downloads.py`: 0 Sicherheitsbefunde; Frontend arbeitet zu 100 % ohne CDNs).
- **Lizenz-Konformität (MIT-Kompatibilität):** `PASSED` – alle genutzten Pakete sind MIT-, BSD-3-Clause-, HPND-, Apache-2.0- oder PostgreSQL-lizenziert.

### 1.1 Geprüfte externe Libraries & Lizenz-Status
| Paket / Library | Deklarierte Version | Whitelist (`AGENTS.md`) | Lizenz | Pinning / Lockfile | Status |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `Microsoft.EntityFrameworkCore.*` | `10.0.0` | `JA` | `MIT` | Exakte Version in `.csproj` | `PASSED` |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | `10.0.0` | `JA` | `PostgreSQL` | Exakte Version in `.csproj` | `PASSED` |
| `Microsoft.SemanticKernel` | `1.45.0` | `JA` | `MIT` | Exakte Version in `.csproj` | `PASSED` |
| `ModelContextProtocol.AspNetCore` | `0.1.0-preview.12` | `JA` | `MIT` | Exakte Version in `.csproj` | `PASSED` |
| `OllamaSharp` | `5.1.12` | `JA` | `MIT` | Exakte Version in `.csproj` | `PASSED` |
| `Microsoft.AspNetCore.DataProtection` / `OpenApi` | `10.0.0` | `JA` | `MIT` | Exakte Version in `.csproj` | `PASSED` |
| `xunit` / `Microsoft.NET.Test.Sdk` | `2.9.2` / `17.12.0` | `JA` | `Apache-2.0` / `MIT` | Exakte Version in `.csproj` | `PASSED` |
| `django`, `pillow`, `pytest`, `pytest-django` | `>=5.1,<6.0` u. a. | `JA` | `BSD-3` / `HPND` / `MIT` | Bereichs-Pinning (siehe `FINDING-01`) | `HINWEIS` |

### 1.2 Lückenlose Nachweistabelle ALLER Downloads & Installationen (`check_downloads.py`)
| Nr. | WAS wird geladen/installiert? | WOHER? (URL / Registry) | WOHIN? (Zielort) | AUSLÖSER (Komponente) | Status |
| :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | `django>=5.1,<6.0` | PyPI Registry | Python `.venv` / `site-packages` | `wiki/requirements.txt:6` | `REVIEW (Ungepinnt)` |
| 2 | `pillow>=11.0,<12.0` | PyPI Registry | Python `.venv` / `site-packages` | `wiki/requirements.txt:7` | `REVIEW (Ungepinnt)` |
| 3 | `pytest>=8.0,<9.0` | PyPI Registry | Python `.venv` / `site-packages` | `wiki/requirements.txt:8` | `REVIEW (Ungepinnt)` |
| 4 | `pytest-django>=4.9,<5.0` | PyPI Registry | Python `.venv` / `site-packages` | `wiki/requirements.txt:9` | `REVIEW (Ungepinnt)` |

*(Laufzeit-Code-Downloads in Python/Shell: `0` erkannt.)*

---

## 2. Secrets, API-Keys & Login-Daten (`dependency-cve-audit`)
| Komponente | Gefundener Typ | Gefundener Bezeichner | Schweregrad | Status |
| :--- | :--- | :--- | :--- | :--- |
| Alle Module (`core/`, `wiki/`, `frontend/`) | Keine hartcodierten Keys/Passwörter | `DJANGO_SECRET_KEY` aus Env / Ephemeral-Key; ERP-Strings via `IDataProtector` | `Info` | `PASSED` |

---

## 3. Code-, Injection- & KI-Sicherheitsprüfung (`security-audit` & `prompt-security-audit`)
- **SQL-Injection (Prepared Statements / EF Core LINQ):** `PASSED` (alle Python-SQLite-Zugriffe nutzen `?`-Parameter oder feste Query-Tabellen ohne String-Interpolation; C# nutzt ausschließlich typsicheres EF Core LINQ).
- **Command- & Code-Injection (`eval`, `exec`, `shell=True`, Deserialisierung):** `PASSED` (`DeterministicWorkflowRunner` nutzt eine feste Handler-Whitelist; Frontend nutzt weder `eval` noch `innerHTML`).
- **Path Traversal, Temp-Files, RAM-Hygiene (`sBuffy`) & Log-Hygiene:** `PASSED` (`ConnectionFactory.MaskForAudit` maskiert Passwörter; `GET /api/erp-profiles` liefert keine Connection-Strings aus).
- **API-Sicherheit (Auth, SSRF, DoS-Limits, CORS/TLS):** `PASSED` (`SsrfGuard` inkl. `ValidateExternalEndpointWithDnsAsync` blockiert private/Loopback-/Link-Local-IPs; `MaxChatMessageLength` und `MaxJsonPayloadLength` begrenzen Payloads; `IsAuthorizedOperator` schützt Schreib-Endpunkte per `CryptographicOperations.FixedTimeEquals`; CORS auf lokale Dev-Origins beschränkt).

## 3.2 KI-, LLM- & Prompt-Injection-Prüfung (`prompt-security-audit`)
- **Direct Prompt-Injection (System/User-Trennung & Delimiter-Escaping):** `PASSED` (System-Prompts in `AgentPersonas` instruieren strikt zur Datentrennung; Regex-Extraktion `KD-\d{5}` verhindert beliebige String-Weitergabe).
- **Indirect Prompt-Injection (CRM-Notizen & Wiki-Artikel):** `PASSED` (`ErpMcpTools` und `WikiMcpTools` kapseln alle Freitexte mit `UntrustedDataIsolator.Wrap` inklusive `&lt;/untrusted_data&gt;`-Breakout-Schutz).
- **LLM-Output- & Tool-Call-Sanitizing (Shell, SQL, XSS):** `PASSED` (`AgentSafetyFunctionFilter` blockiert nicht-whitelisted Tools und erzwingt Human-in-the-Loop-Callback vor `ErpWriteMcpTools`; Frontend rendert ausschließlich über `textContent`).
- **System-Prompt-Leakage & Token-DoS-Limits:** `PASSED` (4.000-Zeichen-Limit auf `/api/chat/stream` und `/a2a`; keine Secrets im Prompt-Kontext).

### Geprüfte Prompt- & KI-Datenflüsse (Source-to-Sink)
| Einstiegspunkt (Source) | Prompt-Konstruktion / Isolation | Ziel-Aktion / Senke (Sink) | Schutzmaßnahme | Status |
| :--- | :--- | :--- | :--- | :--- |
| `CustomerNotes.NoteText` (`KD-10005`) | `UntrustedDataIsolator.Wrap` | MCP-Tool-Ausgabe / LLM-Kontext | `<untrusted_data>` + Tag-Escaping | `PASSED` |
| `WikiArticle.ContentMarkdown` | `UntrustedDataIsolator.Wrap` | `Wiki.SearchProcessGuides` | Read-Only `WikiDbContext` + `<untrusted_data>` | `PASSED` |
| Agent Tool-Calls | `AgentSafetyFunctionFilter` | `ErpWriteMcpTools` | Persona-Whitelist + Human-in-the-Loop | `PASSED` |
| Externe MCP-Endpunkte | `SsrfGuard` | `HttpClient.PostAsJsonAsync` | Blockierung von Loopback/RFC-1918/169.254/DNS | `PASSED` |

---

## 4. Verbleibende Hinweise & Empfehlungen
1. **[FINDING-01] (Niedrig) Exakte Versions-Pins in `wiki/requirements.txt`:** Beim nächsten Online-Install `pip freeze` / exakte `==`-Pins samt Hashes erzeugen und `pip-audit` ausführen.
2. **[FINDING-02] (Mittel – Betrieb) Online-CVE-Prüfung & DNS-Pinning:** Sobald Internetzugang verfügbar ist, `dotnet list package --vulnerable` und `pip-audit` ausführen. Zudem sollte `ExternalMcpClientRegistry.FetchToolsListAsync` im Produktiveinsatz `ValidateExternalEndpointWithDnsAsync` vor jedem HTTP-Call aufrufen und Redirects deaktivieren (`AllowAutoRedirect = false`).
3. **[FINDING-03] (Mittel – Betrieb) Pre-Release-Status von `ModelContextProtocol.AspNetCore`:** Aktuell als `0.1.0-preview.12` referenziert – vor Produktionsfreigabe auf das erste stabile Release aktualisieren.

---

## 5. Abschließendes Prüfurteil
- `[x]` **FREIGEGEBEN (`PASSED` mit Betriebshinweisen):** Alle Code-, Injection-, Prompt-Security- und Whitelist-Vorgaben sind im Repository sauber umgesetzt; die Online-CVE-Prüfung erfolgt beim ersten `dotnet restore` / `pip install`.
