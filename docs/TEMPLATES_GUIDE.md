# Vorlagen- & Skill-Katalog (`templates/`)

Ausführliche Anleitung zur Nutzung der wiederverwendbaren Antigravity-Musterdateien in [`templates/`](../templates/). Die Struktur spiegelt 1:1 das bewährte Produktions-Setup wider, das sich in realen Projekten (u. a. Flutter/Dart- und Python-Projekten) direkt bewährt hat.

---

## 1. Übersicht der Musterdateien

```text
templates/
├── AGENTS.md.template                        # Universelle Haupt-Richtlinie + 4-Agenten-Workflow
├── GEMINI.md.template                        # Hierarchische Workspace-Regeln für Antigravity
├── docs/
│   └── JOURNAL.md.template                   # Start-Vorlage für das Projekt-Journal
└── .agents/
    └── skills/                               # 12 produktive Skills (Progressive Disclosure)
        ├── api-documentation/SKILL.md
        ├── code-quality-linting/SKILL.md
        ├── code-refactoring/SKILL.md
        ├── gitignore-analyzer/SKILL.md
        ├── performance-profiling/SKILL.md
        ├── security-audit/
        │   ├── SKILL.md
        │   └── scripts/check_downloads.py
        ├── tech-docs/SKILL.md
        ├── test-e2e/SKILL.md
        ├── test-ui/SKILL.md
        ├── ui-preview/SKILL.md
        ├── unit-testing/SKILL.md
        └── user-docs/SKILL.md
```

---

## 2. Universelle Platzhalter (`{{...}}`)

Sowohl [`AGENTS.md.template`](../templates/AGENTS.md.template), [`GEMINI.md.template`](../templates/GEMINI.md.template), [`JOURNAL.md.template`](../templates/docs/JOURNAL.md.template) als auch die Skill-Berichtsvorlagen nutzen ein einheitliches Platzhalter-Schema:

| Platzhalter | Bedeutung | Beispiele (Python / Flutter) |
| :--- | :--- | :--- |
| `{{PROJECT_NAME}}` | Name des Projekts / Repositories | `scanning-app`, `mtg-hub`, `inventory-api` |
| `{{PROJECT_GOAL}}` | Fachliches Kernziel der Anwendung | *"Offline-Dokumenten-Scanner-App in Flutter..."* |
| `{{TECH_STACK}}` | Sprache, Framework, Architektur & Persistenz | `Flutter 3.47+ / Dart 3.13+` oder `Python 3.12+, FastAPI, SQLite` |
| `{{ALLOWED_LIBRARIES}}` | Explizit freigegebene Drittanbieter-Pakete (Whitelist) | `camera, path_provider, path, pdf` oder `fastapi, pydantic, pytest` |
| `{{TEST_COMMAND}}` | Befehl zum Ausführen der Test-Suite | `flutter test` oder `pytest tests/ -v --tb=short` |
| `{{LINT_COMMAND}}` | Befehl für statische Analyse & Formatierung | `flutter analyze` oder `ruff check src/ && mypy src/` |
| `{{LICENSE}}` | Projektlizenz (Default: MIT) | `MIT-Lizenz` |
| `{{MODULE_NAME}}` | Name des Haupt-Packages (optional) | `core`, `user_management` |
| `{{PROJECT_PHASES}}` | Entwicklungsphasen (z. B. Phase 1 MVP ➔ Phase 2 Production) | Projektspezifische Roadmap |
| `{{ASCII_ARCHITECTURE_OR_UI}}` | Kompakte ASCII-Skizze der Architektur oder UI | Schichten- oder Layout-Skizze |

---

## 3. Schritt-für-Schritt: Neues Projekt aufsetzen

### Schritt 1: Dateien aus `templates/` kopieren
```bash
# 1. Zielordner anlegen:
mkdir -p mein_projekt/.agents/skills mein_projekt/docs

# 2. Regel-Vorlagen & Journal kopieren:
cp templates/AGENTS.md.template mein_projekt/AGENTS.md
cp templates/GEMINI.md.template mein_projekt/GEMINI.md
cp templates/docs/JOURNAL.md.template mein_projekt/docs/JOURNAL.md

# 3. Alle 12 Skills inkl. security-audit-Skript (check_downloads.py) kopieren:
cp -r templates/.agents/skills/* mein_projekt/.agents/skills/
```

### Schritt 2: Platzhalter befüllen
1. Öffne `AGENTS.md`, `GEMINI.md` und `docs/JOURNAL.md` im neuen Projekt und ersetze alle `{{...}}`-Platzhalter durch die realen Projektwerte.
2. Optional: Passe bei Bedarf projektspezifische Befehle (z. B. `flutter test` / `flutter analyze` statt `pytest` / `ruff`) auch direkt in den kopierten Skills `unit-testing`, `code-quality-linting`, `code-refactoring` und `security-audit` an – oder belasse sie generisch über `AGENTS.md`.
3. Prüfe die `.gitignore` mit dem Skill `/gitignore-analyzer`, damit keine Secrets, Build-Artefakte oder IDE-Dateien ins Repository gelangen.

---

## 4. Alle 12 Skills im Überblick

### A) Qualitätssicherung & Tests (mit Fail-Fast-Gate)

| Skill | Pfad | Zweck & Output |
| :--- | :--- | :--- |
| **`unit-testing`** | [`templates/.agents/skills/unit-testing/SKILL.md`](../templates/.agents/skills/unit-testing/SKILL.md) | Verbindlicher QA-Skill für den `tester`-Agenten. Führt headless Unit-Tests & Coverage aus, erzwingt die Fail-Fast-Abbruchregel (`kill` des Security-Audits bei Fehlern) und erstellt `docs/unit_test_report.md`. |
| **`test-ui`** | [`templates/.agents/skills/test-ui/SKILL.md`](../templates/.agents/skills/test-ui/SKILL.md) | Headless UI-, Widget- und State-Machine-Tests (z. B. Flutter Widget-Tests, Qt `offscreen` oder Web-UI) inkl. Fail-Fast und `docs/ui_test_report.md`. |
| **`test-e2e`** | [`templates/.agents/skills/test-e2e/SKILL.md`](../templates/.agents/skills/test-e2e/SKILL.md) | Vollständiger End-to-End-Pipeline-Test über alle Schichten hinweg inkl. Latenzmessung und `docs/e2e_test_report.md`. |

### B) Sicherheit & Repository-Hygiene

| Skill | Pfad | Zweck & Output |
| :--- | :--- | :--- |
| **`security-audit`** | [`templates/.agents/skills/security-audit/SKILL.md`](../templates/.agents/skills/security-audit/SKILL.md) + [`check_downloads.py`](../templates/.agents/skills/security-audit/scripts/check_downloads.py) | Tiefenprüfung für den `security-specialist`-Agenten über 5 Sicherheitsdimensionen (siehe Abschnitt 5) und verbindlicher Bericht in `docs/security_audit_report.md`. |
| **`gitignore-analyzer`** | [`templates/.agents/skills/gitignore-analyzer/SKILL.md`](../templates/.agents/skills/gitignore-analyzer/SKILL.md) | Prüft untracked Files, erkennt große Binär-/Modell-Dateien, Caches sowie `.env`/Private Keys und pflegt eine saubere `.gitignore`. |

### C) Code-Qualität, Refactoring & Performance

| Skill | Pfad | Zweck & Output |
| :--- | :--- | :--- |
| **`code-quality-linting`** | [`templates/.agents/skills/code-quality-linting/SKILL.md`](../templates/.agents/skills/code-quality-linting/SKILL.md) | Statische Analyse, Formatierung, Typprüfung sowie Checkliste für Sprach- (`sBuffy`/`iBuffy`), Kommentar- und Clean-Code-Konventionen. |
| **`code-refactoring`** | [`templates/.agents/skills/code-refactoring/SKILL.md`](../templates/.agents/skills/code-refactoring/SKILL.md) | Verhaltensbewahrendes Refactoring nach SOLID/SRP mit Pflicht-Test-Sicherheitsnetz und Abstimmung mit dem `researcher` bei Strukturänderungen. |
| **`performance-profiling`** | [`templates/.agents/skills/performance-profiling/SKILL.md`](../templates/.agents/skills/performance-profiling/SKILL.md) | Strukturierte Laufzeit-, Speicher- und Frame-Analyse nach dem Prinzip „Messen statt Raten“ (Baseline, Bottleneck-Isolierung, Vorher/Nachher-Beleg) ➔ `docs/performance_report.md`. |

### D) Dokumentation, Diagramme & UI-Vorschau

| Skill | Pfad | Zweck & Output |
| :--- | :--- | :--- |
| **`ui-preview`** | [`templates/.agents/skills/ui-preview/SKILL.md`](../templates/.agents/skills/ui-preview/SKILL.md) | Rendert echte High-Res-Screenshots nach `docs/img/`, erklärt jeden Screen in `docs/UI_PREVIEW.md` und erstellt zusätzlich das interaktive Antigravity-Karussell-Artifact (`ui_preview_walkthrough.md`). |
| **`tech-docs`** | [`templates/.agents/skills/tech-docs/SKILL.md`](../templates/.agents/skills/tech-docs/SKILL.md) | Technische Architektur-, Entwickler- und API-Doku (`docs/TECHNICAL_DOCS.md`) mit verbindlichen **Mermaid-UML-Diagrammen** (Schichten-, Klassen-, Sequenz-, Zustands- & ER-Diagramm) und `docs/JOURNAL.md`-Schema. |
| **`user-docs`** | [`templates/.agents/skills/user-docs/SKILL.md`](../templates/.agents/skills/user-docs/SKILL.md) | Endbenutzer-Handbuch (`docs/USER_GUIDE.md` / `docs/user_guide.html`) mit User-Journey-, Status- und Troubleshooting-Diagrammen sowie strenger **Zero-CDN / 100 %-Offline-Garantie**. |
| **`api-documentation`** | [`templates/.agents/skills/api-documentation/SKILL.md`](../templates/.agents/skills/api-documentation/SKILL.md) | Standardisiert REST-/Schnittstellen-Dokumentation, Validierungsmodelle und OpenAPI-Exporte. |

---

## 5. Der `security-audit`-Skill & `check_downloads.py` im Detail

Der `security-specialist`-Agent prüft jedes Projekt systematisch entlang von fünf verbindlichen Sicherheitsdimensionen und dokumentiert das Ergebnis datenschutzkonform in `docs/security_audit_report.md`:

1. **Supply-Chain & externe Libraries:**
   - Whitelist-Abgleich gegen `{{ALLOWED_LIBRARIES}}`, CVE-Prüfung (`pip-audit`, `cargo audit`, Lockfile-Analyse) sowie Prüfung auf Typosquatting, verdächtige Install-Hooks (`setup.py`, `postinstall`, `build.rs`) und versteckte Netzwerk-/Telemetrie-Bibliotheken.
2. **Lückenloses Inventar ALLER Downloads & Installationen:**
   - Tabellarischer Nachweis für jeden einzelnen Vorgang im Projekt: **Was** wird geladen/installiert, **Woher** (URL/Registry + HTTPS/SHA256-Prüfung), **Wohin** im Dateisystem und **Auslöser** (inkl. Prüfung auf `local_files_only=True` bei lokalen KI-Modellen).
3. **Hardcoded Secrets & Zugangsdaten:**
   - Automatisierter Regex- und Shannon-Entropie-Scan auf API-Keys (`sk-...`, `hf_...`, `ghp_...`, `AIza...`, `AKIA...`), Passwörter, Tokens, Private Keys und ungeschützte `.env`-Dateien.
4. **Injection-Prüfung (SQL, Prompt, Command & Dateisystem):**
   - **SQL-Injection:** Zwingend parametrisierte Queries / Prepared Statements.
   - **Prompt-Injection (Direct & Indirect):** Strikt getrennte System-/User-Rollen, Delimiter und Validierung externer Datenquellen vor Folgeaktionen.
   - **Command-/Code-Injection & RAM-Hygiene:** Verbot von `eval()`, `exec()`, `shell=True`, `pickle.loads()`, unsicherem `yaml.load()` und vorhersehbaren `/tmp`-Pfaden.
5. **API- & System-Angriffsvektoren:**
   - Prüfung auf Auth-Bypass, BOLA/IDOR, fehlendes Rate-Limiting/DoS, SSRF, Path Traversal und überpermissive CORS-Regeln – bei jedem Befund mit konkretem Angriffsszenario, Beispiel-Payload, Source-to-Sink-Datenfluss und Fix-Vorschlag.

### Scanner direkt im Terminal ausführen
```bash
# Im Zielprojekt (nach dem Kopieren der Skills):
python3 .agents/skills/security-audit/scripts/check_downloads.py
```
Das Skript nutzt ausschließlich die **Python-Standardbibliothek** (keine Zusatzpakete nötig), folgt selbst der `sBuffy`/`iBuffy`-Konvention und liefert Exit-Code `0` bei sauberem Stand bzw. `1` bei Befunden.
