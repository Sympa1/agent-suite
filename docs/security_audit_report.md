# Sicherheits-, Code- & Supply-Chain-Auditbericht: `agent-suite`

- **Datum & Uhrzeit:** 2026-11-29 10:29:19 UTC
- **Prüfer:** `security-specialist`
- **Ausgeführte Security-Skills:** `security-audit`, `dependency-cve-audit` (+ `check_downloads.py`), `prompt-security-audit`
- **Gesamtbewertung:** `SECURE (PASSED – 2 neue SAST/Prompt-Befunde direkt im Code behoben; Online-CVE ausstehend)`
- **Befund-Übersicht:** `0 Kritisch offen | 0 Hoch offen | 2 Mittel (Offline/Preview) | 1 Niedrig`

---

## 1. Supply-Chain, Externe Libraries & CVE-Prüfung (`dependency-cve-audit`)
- **Whitelist-Konformität (`AGENTS.md`):** `PASSED` (alle Pakete stehen auf der `AGENTS.md`-Whitelist; kein Dapper).
- **CVE- & Vulnerability-Check externer Libraries:** `OFFLINE AUSSTEHEND` (`pip-audit` und `dotnet list package --vulnerable` benötigen Registry-Zugriff).
- **Malicious Code, Install-Hooks & Telemetrie:** `100 % sauber` (`check_downloads.py`: 0 Sicherheitsbefunde; Zero-CDN-Frontend).
- **Lizenz-Konformität (MIT-Kompatibilität):** `PASSED` (MIT-`LICENSE` im Root vorhanden; alle Pakete MIT/BSD-3/HPND/Apache-2.0/PostgreSQL).

### 1.1 Nachweistabelle ALLER Downloads & Installationen (`check_downloads.py`)
| Nr. | WAS wird geladen/installiert? | WOHER? (Registry) | WOHIN? | AUSLÖSER | Status |
| :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | `django>=5.1,<6.0` | PyPI | `.venv` | `wiki/requirements.txt:6` | `REVIEW (Ungepinnt)` |
| 2 | `pillow>=11.0,<12.0` | PyPI | `.venv` | `wiki/requirements.txt:7` | `REVIEW (Ungepinnt)` |
| 3 | `pytest>=8.0,<9.0` | PyPI | `.venv` | `wiki/requirements.txt:8` | `REVIEW (Ungepinnt)` |
| 4 | `pytest-django>=4.9,<5.0` | PyPI | `.venv` | `wiki/requirements.txt:9` | `REVIEW (Ungepinnt)` |

*(0 Laufzeit-Downloads im Code.)*

---

## 2. Secrets, API-Keys & Login-Daten (`dependency-cve-audit`)
- Keine hartcodierten Passwörter, Tokens oder API-Keys gefunden (`DJANGO_SECRET_KEY` aus Env/Ephemeral, ERP-Strings über `IDataProtector`, `X-AgentSuite-Operator-Key` über `CryptographicOperations.FixedTimeEquals`).

---

## 3. Code-, Injection- & KI-Sicherheitsprüfung (`security-audit` & `prompt-security-audit`)
- **SQL-Injection & SQL-Node-Sandbox (`SafeSqlQueryValidator`):** `PASSED` (nur `SELECT` auf 16 Whitelist-Tabellen, Bindung über `SqliteParameter`, Blockade von `UNION`/`INTERSECT`/`EXCEPT`/Komma-Joins/`sqlite_master`/`CustomerNotes`/Schema-Punkten).
- **Command-/Code-Injection:** `PASSED` (`DeterministicWorkflowRunner` ohne `eval`/Reflection; Zyklus- und `MaxGraphSteps = 50`-Limit; Frontend ohne `eval`/`innerHTML`).
- **SSRF & API-Sicherheit:** `PASSED` (`SsrfGuard.ValidateExternalEndpointWithDnsAsync` + `AllowAutoRedirect = false`; Payload-Limits 4.000/32.768 Zeichen).
- **Prompt-Injection (`AgentChatService`, `UntrustedDataIsolator`, `RegisterAiStepHandler`):** `PASSED` (`ChatHistory` mit getrennter System-/User-Rolle, `<untrusted_data>`-Kapselung für CRM-Notizen, Wiki-Artikel und Workflow-Vor-Node-Daten).

---

## 4. Identifizierte & behobene Findings sowie Rest-Hinweise

### [FINDING-SAST-01] (BEHOBEN) Komma-Join- & `UNION`-Bypass in `SafeSqlQueryValidator`
- **Schweregrad & Kategorie:** `HOCH (Behoben)` – SQL-Filter-Bypass
- **Betroffene Komponente:** `SafeSqlQueryValidator.TryValidateReadOnlySelect`
- **Angriffsvektor (vorher):** `SELECT * FROM Customers, sqlite_master` oder `SELECT * FROM Customers UNION SELECT * FROM CustomerNotes` hätte über Komma-Join oder fehlende `UNION`/`CustomerNotes`-Sperre nicht freigegebene Tabellen lesen können.
- **Umgesetzter Fix:** Explizite Sperre für `UNION`, `INTERSECT`, `EXCEPT`, `INTO`, `SQLITE_MASTER`, `SQLITE_SCHEMA`, `CUSTOMERNOTES`, Komma-Joins nach `FROM` sowie Schema-Präfixe (`.`).

### [FINDING-PROMPT-02] (BEHOBEN) Fehlende `<untrusted_data>`-Kapselung im Workflow-`ai_step`-Handler
- **Schweregrad & Kategorie:** `MITTEL (Behoben)` – Indirect Prompt Injection
- **Betroffene Komponente:** `Program.cs` (`RegisterAiStepHandler`)
- **Umgesetzter Fix:** `prevData` aus Vor-Nodes wird vor Weiterverarbeitung über `UntrustedDataIsolator.Wrap("WorkflowPrevNode", prevData)` gekapselt.

### Offene Betriebs-/Online-Hinweise
1. **[OFFEN-01] (Niedrig):** Exakte `==`-Pins + `pip-audit` für `wiki/requirements.txt` beim Online-Install erzeugen.
2. **[OFFEN-02] (Mittel):** `dotnet list package --vulnerable` ausführen und `ModelContextProtocol.AspNetCore` (`0.1.0-preview.12`) vor Produktion auf stabiles Release aktualisieren.

---

## 5. Abschließendes Prüfurteil
- `[x]` **FREIGEGEBEN (`PASSED` mit Offline-Betriebshinweisen):** Alle im Audit identifizierten Code-Findings wurden direkt behoben und durch Tests abgesichert.
