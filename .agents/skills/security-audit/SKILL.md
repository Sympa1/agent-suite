---
name: security-audit
description: Tiefgehendes Code- & Architektur-Sicherheitsaudit (SAST) für den security-specialist (Gemini 4 Carbon / pro). Prüft Datenflüsse (Source-to-Sink) auf SQL-Injection, Command-/Code-Injection, unsichere Deserialisierung, Path Traversal, SSRF, Auth-Bypass, BOLA/IDOR sowie Tempfile- und RAM-Hygiene (sBuffy) und führt den Gesamtreport docs/security_audit_report.md zusammen.
---

# SKILL: Deep Code, Injection & API Security Audit (`security-audit`)

> **Rolle & Einsatzzweck im 5-Agenten-Workflow:**
> Dieser Skill ist das Haupt-Prüfprotokoll für den **`security-specialist`-Agenten** (Read-Only, `EnableWriteTools=False`) auf **Gemini 4 Carbon (`Model="pro"`)**.
> Damit Carbon seine volle Reasoning-Tiefe (*Thinking-Tokens*) auf komplexe Code-Logik und mehrstufige Datenflüsse konzentrieren kann, ist die Sicherheitsprüfung modular in **3 Spezial-Skills** unterteilt:
> 1. **`security-audit` (dieser Skill – Carbon / `pro`):** Tiefe Quellcode-, Datenfluss- (Source-to-Sink), SQL-/Command-Injection- und API-/Auth-Prüfung sowie Zusammenführung des Berichts `docs/security_audit_report.md`.
> 2. **[`dependency-cve-audit`](../dependency-cve-audit/SKILL.md) (Hydrogen / `flash` oder Carbon):** Externe Libraries, Whitelist (`AGENTS.md`), bekannte CVEs, `check_downloads.py` (Inventar aller Downloads) und Hardcoded Secrets.
> 3. **[`prompt-security-audit`](../prompt-security-audit/SKILL.md) (Carbon / `pro` – bei KI-/LLM-Projekten):** Direct & Indirect Prompt-Injection, Delimiter-Isolation und LLM-Output-/Tool-Call-Sanitizing.
>
> **Fail-Fast-Regel:** Meldet ein parallel laufender Test-Agent (`tester` oder `ux-reviewer`) einen Fehler, wird das Security-Audit **sofort abgebrochen (`manage_subagents(Action="kill")`)**.

---

## 1. SQL-Injection, Command-/Code-Injection & Deserialisierung (SAST)

Verfolge jeden Datenfluss von der Eingabequelle (*Source*: UI-Feld, HTTP-Request, CLI-Parameter, Datei-Import, IPC) bis zur kritischen Senke (*Sink*):

### 1.1 SQL-Injection (SQLi)
- Prüfe sämtliche Datenbank-Zugriffe (`cursor.execute`, `executemany`, `session.execute`, `raw()`, `text()`, Query-Builder).
- **Strikt verboten:** Jegliche String-Konkatenation (`+`), `f"SELECT ... {var}"`, `.format()` oder `%`-Formatierung in SQL-Statements – auch nicht bei `ORDER BY`, Tabellen- oder Spaltennamen ohne strikte Enum-/Whitelist-Prüfung!
- **Zwingend gefordert:** Ausschließliche Verwendung parametrisierter Queries / Prepared Statements (`?` bzw. `:param`).

### 1.2 Command- & Code-Injection
- **Strikt verboten:** `eval()`, `exec()`, `compile()`, `os.system()`, `os.popen()` sowie `subprocess.Popen/run(..., shell=True)`.
- **Zwingend gefordert:** Prozessaufrufe ausschließlich als Listen-Array (`subprocess.run(["binary", arg1, arg2], shell=False, check=True)`) mit strikt validierten Argumenten (Schutz vor Argument-Injection wie `--option=...`).

### 1.3 Unsichere Deserialisierung & XML/YAML-Parser
- **Strikt verboten:** `pickle.loads()`, `marshal`, `shelve`, `yaml.load()` (ohne `SafeLoader`) oder XML-Parser ohne XXE-Schutz (*XML External Entity*).
- **Zwingend gefordert:** Ausschließliche Nutzung von `json` (Standardbibliothek), `yaml.safe_load()` und strikt typisierten Datenmodellen (z. B. Pydantic / Dataclasses mit Validierung).

---

## 2. Dateisystem, Path Traversal, Race Conditions & RAM-Hygiene

1. **Path Traversal (`../`):**
   - Jeder Dateipfad, der ganz oder teilweise aus Benutzereingaben, Archiv-Einträgen (`zip`/`tar` – *Zip-Slip*!) oder externen Requests stammt, muss über `Path.resolve()` normalisiert und zwingend mit `.is_relative_to(ALLOWED_BASE_DIR)` gegen das erlaubte Zielverzeichnis geprüft werden.
2. **Sichere Temp-Files & Berechtigungen (TOCTOU / Race Conditions):**
   - Niemals vorhersagbare Dateinamen in `/tmp` oder ungeschützten Cache-Ordnern anlegen.
   - Immer das Standardmodul `tempfile` (`NamedTemporaryFile` / `mkstemp`) mit restriktiven Dateirechten (`0600` – nur aktueller Nutzer) verwenden.
3. **RAM-Flushing & Log-Hygiene (`sBuffy`):**
   - Sensible Puffer (Passwort-/Token-Puffer `sBuffy`, entschlüsselte Schlüssel, private Audio-/Dokument-Puffer) müssen nach Gebrauch geleert/überschrieben werden.
   - In Log-Dateien, Crash-Reports oder Exceptions dürfen niemals Klartext-Passwörter, Tokens oder vertrauliche Nutzerdaten ausgegeben werden.

---

## 3. API-, Netzwerk- & Zugriffssteuerungs-Schwachstellen

Untersuche alle APIs, lokalen Server, IPC-Schnittstellen und Handler auf:
1. **Authentication Bypass & Session-Schwachstellen:** Fehlende Auth-Prüfung auf Endpunkten, schwaches Passwort-Hashing (zwingend `argon2` oder `bcrypt`, niemals schlichtes SHA256/MD5), fehlende Token-Signatur- oder Ablaufprüfung (`exp`).
2. **Broken Object Level Authorization (BOLA / IDOR):** Zugriff auf Datensätze durch Manipulation von IDs ohne serverseitige Besitz-/Mandantenprüfung (`resource.owner_id == current_user.id`).
3. **Server-Side Request Forgery (SSRF) & Offene Weiterleitungen:** Abrufen vom Nutzer übergebener URLs ohne Blockade lokaler/interner IP-Bereiche (`127.0.0.1`, `localhost`, `169.254.169.254`, `10.0.0.0/8`, `192.168.0.0/16`, `file://`).
4. **Denial of Service (DoS) & Ressourcen-Limits:** Fehlende Größenlimits bei Datei-Uploads/Streams, unbegrenzte Schleifen/Rekursionen, fehlende Timeouts bei Netzwerk-/Prozessaufrufen oder fehlendes Rate-Limiting.
5. **CORS, TLS & Security-Header:** Überpermissive CORS-Regeln (`allow_origins=["*"]` mit Credentials) oder deaktivierte TLS-Zertifikatsprüfung (`verify=False`).

---

## 4. Pflicht zur Beschreibung konkreter Angriffsvektoren

Für **jede identifizierte Schwachstelle** muss im Bericht detailliert beschrieben werden:
- **Angriffsszenario & Vorbedingungen:** Wer kann wie angreifen?
- **Konkreter Beispiel-Payload:** Exakter Request, CLI-Aufruf, Pfad-, SQL- oder Prompt-Injection-Payload.
- **Datenfluss (Source-to-Sink):** Exakter Weg der Eingabe von der Einstiegskomponente bis zur verwundbaren Funktion.
- **Verbindlicher Fix:** Direkt umsetzbarer, sicherer Code-Vorschlag für den `coder`-Agenten.

---

## 5. Verbindliches Gesamt-Bericht-Template (`docs/security_audit_report.md`)

Führe nach Ausführung von `security-audit`, [`dependency-cve-audit`](../dependency-cve-audit/SKILL.md) (inkl. `check_downloads.py`) und – falls KI/Prompts genutzt werden – [`prompt-security-audit`](../prompt-security-audit/SKILL.md) alle Ergebnisse in `docs/security_audit_report.md` zusammen.

> **Wichtig (Datenschutz & Public-Repo-Konformität):** In `docs/security_audit_report.md` dürfen **keine persönlichen Entwickler-Systempfade** (wie `/home/<username>/...` oder `C:\Users\<username>\...`) stehen! Verwende ausschließlich Komponenten- und Modulnamen (oder projektrelative Pfade wie `src/...`).

```markdown
# Sicherheits-, Code- & Supply-Chain-Auditbericht: {{PROJECT_NAME}}

- **Datum & Uhrzeit:** [YYYY-MM-DD HH:MM:SS]
- **Prüfer:** `security-specialist` (Gemini 4 Carbon / `pro`)
- **Ausgeführte Security-Skills:** `security-audit`, `dependency-cve-audit` (+ `check_downloads.py`)[, `prompt-security-audit`]
- **Gesamtbewertung:** `[SECURE (PASSED) | ACTION REQUIRED (FAILED)]`
- **Befund-Übersicht:** `X Kritisch | Y Hoch | Z Mittel | W Niedrig`

---

## 1. Supply-Chain, Externe Libraries & CVE-Prüfung (`dependency-cve-audit`)
- **Whitelist-Konformität (`{{ALLOWED_LIBRARIES}}`):** `[PASSED / VERSTOSS]`
- **CVE- & Vulnerability-Check externer Libraries:** `[0 bekannte CVEs gefunden / Details]`
- **Malicious Code, Install-Hooks & Telemetrie:** `[100 % sauber / Befunde]`

### 1.1 Geprüfte externe Libraries & CVE-Status
| Paket / Library | Version | Whitelist (`AGENTS.md`) | Bekannte CVEs | Status |
| :--- | :--- | :--- | :--- | :--- |
| `[Paketname oder "Nur Standardbibliothek"]` | `[-]` | `JA` | `0 bekannte CVEs` | `PASSED` |

### 1.2 Lückenlose Nachweistabelle ALLER Downloads & Installationen (`check_downloads.py`)
| Nr. | WAS wird geladen/installiert? | WOHER? (URL / Registry + HTTPS/SHA256) | WOHIN? (Zielort) | AUSLÖSER (Komponente) | Status |
| :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | `[0 Laufzeit-Downloads erkannt]` | `-` | `-` | `check_downloads.py` | `OK` |

---

## 2. Secrets, API-Keys & Login-Daten (`dependency-cve-audit`)
| Komponente | Gefundener Typ | Gefundener Bezeichner | Schweregrad | Status |
| :--- | :--- | :--- | :--- | :--- |
| `[Alle Module & Configs]` | `[Keine hardcodierten Keys/Passwörter gefunden]` | `-` | `Info` | `PASSED` |

---

## 3. Code-, Injection- & KI-Sicherheitsprüfung (`security-audit` & `prompt-security-audit`)
- **SQL-Injection (Prepared Statements):** `[PASSED / FAILED / N/A]`
- **Command- & Code-Injection (`eval`, `exec`, `shell=True`, Deserialisierung):** `[PASSED / FAILED]`
- **Path Traversal, Temp-Files, RAM-Flushing (`sBuffy`) & Log-Hygiene:** `[PASSED / FAILED]`
- **Direct & Indirect Prompt-Injection / LLM-Output-Sanitizing:** `[PASSED / FAILED / N/A]`
- **API-Sicherheit (Auth, BOLA/IDOR, SSRF, DoS-Limits, CORS/TLS):** `[PASSED / FAILED / N/A]`

---

## 4. Identifizierte Schwachstellen & Konkrete Angriffsvektoren

*(Für jeden Befund einen Block anlegen; falls 0 Befunde vorliegen, explizit „Keine ausnutzbaren Angriffsvektoren identifiziert" vermerken.)*

### [FINDING-01] `[Kurztitel der Schwachstelle]`
- **Schweregrad & Kategorie:** `[KRITISCH / HOCH / MITTEL] – [z. B. SQL-Injection / Prompt-Injection / CVE / Path Traversal]`
- **Betroffene Komponente:** `[Komponenten- und Methodenname ohne Systempfad]`
- **Konkreter Angriffsvektor:**
  - **Angriffsszenario:** `[Wie geht der Angreifer vor?]`
  - **Beispiel-Payload:** ``[Konkreter bösartiger Input / Request / Prompt]``
  - **Datenfluss (Source-to-Sink):** `[Eingabe-Komponente -> Verarbeitung -> Kritische Senke]`
  - **Auswirkung (Impact):** `[Konsequenz bei erfolgreicher Ausnutzung]`
- **Verbindlicher Fix für den `coder`-Agenten:**
  ```python
  # Konkreter, sicherer Code-Fix
  ```

---

## 5. Abschließendes Prüfurteil
- `[ ]` **FREIGEGEBEN (`PASSED`):** Alle Code-, Injection-, CVE- und Supply-Chain-Vorgaben sind vollständig erfüllt.
- `[ ]` **ZURÜCKGEWIESEN (`FAILED`):** Rückgabe an den `coder`-Agenten zur verpflichtenden Behebung der dokumentierten Findings.
```
