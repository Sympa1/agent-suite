# AGENTS.md – Zentrale Projekt-Steuerung & Agent Harness (`agent_suite`)

> **Zweck dieser Datei:**
> Diese Datei definiert das verbindliche **Agent Harness** (Architektur-, Code-, Dokumentations- und Multi-Agenten-Regeln) für das Repository `agent_suite`. Sie wird von **Google Antigravity** automatisch als oberste Richtlinie im Workspace-Root geladen.

---

## 1. Repository-Überblick & Struktur-Konventionen

Dieses Repository ist ein kompakter **Antigravity-Vorlagen-Baukasten** und Nachschlagewerk für wiederverwendbare Projekt-Konfigurationen und Multi-Agenten-Workflows:

- [`README.md`](README.md) – Kompakte Schnellübersicht & Kopierbefehle für den direkten Projektstart.
- [`docs/`](docs/) – Ausführliche Erklärungen zu Antigravity-Grundlagen, Chat-Steuerung, Multi-Agenten-Architektur, Template-Katalog und das Projekt-Journal (`docs/JOURNAL.md`).
- [`templates/`](templates/) – 1:1 wiederverwendbare Antigravity-Musterdateien (`AGENTS.md.template`, `GEMINI.md.template`, `docs/JOURNAL.md.template` und alle 12 Skills unter `.agents/skills/`).

---

## 2. Verbindliche Code-, Namens-, Git- & Dokumentations-Richtlinien

1. **Sprachregelung & Puffer-Konvention (`sBuffy` / `iBuffy`):**
   - **Code-Bezeichner (Klassen, Methoden, Variablen, Dateinamen im Code):** Ausschließlich **Englisch** (`ComprehensiveSecurityScanner`, `scan_all`).
   - **Lokale Hilfs- und Puffer-Variablen:** Für allgemeine String-Puffer bzw. temporäre Text-Sammler wird verbindlich **`sBuffy`** (oder `sBuffy...`/`sBuffer...`) verwendet; für lokale Integer-Puffer, Zähler oder Index-Hilfsvariablen **`iBuffy`** (oder `iBuffy...`/`iBuffer...`).
   - **Kommentare, Docstrings & Markdown-Dokumentation:** Ausschließlich **Deutsch** – präzise, verständlich und auf das fachliche *Warum* fokussiert.
2. **Git-Workflow, Branch-Steuerung & Merge-Freigabe (KRITISCH):**
   - **Strukturiert & sequenziell arbeiten:** Aufgaben werden sauber nacheinander (Feature nach Feature / Bugfix nach Bugfix) abgearbeitet. Ein neuer Branch wird nur eigenständig erstellt, wenn der Nutzer eine **neue Aufgabe** vorgibt.
   - **Branch-Modell:** Features unter **`feat/<kurzname>`**, Bugfixes unter **`bug/<kurzname>`** (Git erlaubt technisch kein `:` in Branch-Namen); **`dev`** dient als dauerhafter Sammel-Branch für neue Features und Bugfixes.
   - **Commits auf Deutsch mit Präfix:** Alle Git-Commit-Nachrichten müssen **auf Deutsch** verfasst werden und einem klaren Präfix-Schema folgen:
     - `feat: <Deutsche Beschreibung, welches neue Feature hinzugekommen ist>`
     - `bugfix: <Deutsche Beschreibung, welcher Fehler behoben wurde>`
     - `refactor: <Deutsche Beschreibung des Code-Umbaus>`
     - `docs: <Deutsche Beschreibung der Dokumentations- oder Journal-Änderung>`
     - `test: <Deutsche Beschreibung der neuen oder angepassten Tests>`
     - `chore: <Deutsche Beschreibung sonstiger Wartungs-/Konfigurationsarbeiten>`
   - **Nur im Arbeits-Branch committen, Merge-Abfrage & Branch-Aufräumen:** Commits erfolgen ausschließlich im jeweiligen `feat/`- oder `bug/`-Branch. Ist eine Aufgabe fertig und verifiziert, **fragt der Agent aktiv**, ob auf **`dev` (Sammel-Branch)** oder **`main`/`master`** gemergt werden soll. Nach **ausdrücklicher Absegnung durch den Nutzer** führt der Agent den Merge durch und löscht den erledigten `feat/`-/`bug/`-Branch (`git branch -d`), während `dev` bestehen bleibt!
3. **Clean Code & Bibliotheks-Whitelist:**
   - Alle Hilfsskripte in diesem Repository (z. B. `templates/.agents/skills/security-audit/scripts/check_downloads.py`) müssen ohne externe Drittpakete direkt mit der **Python-Standardbibliothek** bzw. Standard-Bash laufen.
   - Neue externe Abhängigkeiten oder Downloads dürfen niemals eigenmächtig durch einen Agenten installiert werden, sondern erfordern eine explizite Nutzer-Freigabe.
4. **Projekt-Journal (`docs/JOURNAL.md`) & Public-Repo-Datenschutz:**
   - Architekturentscheidungen, größere Meilensteine und signifikante Refactorings werden chronologisch oben in [`docs/JOURNAL.md`](docs/JOURNAL.md) festgehalten.
   - **Public-Repo-Datenschutz:** In Dokumentationen, Templates und Berichten (`docs/*_report.md`) dürfen **keine persönlichen absoluten Entwicklerpfade** (`/home/<username>/...`, `C:\Users\<username>\...`) oder Geheimnisse enthalten sein; verwende ausschließlich projektrelative Pfade.
5. **Konsistenz bei Antigravity-Skills:**
   - In jedem Skill unter `templates/.agents/skills/<ordner>/SKILL.md` muss das YAML-Attribut `name:` exakt mit dem `<ordner>`-Namen übereinstimmen.

---

## 3. Standard-Multi-Agenten-Workflow (4-Agenten End-to-End Pipeline)

Für komplexe Features, Refactorings und Sicherheitsprüfungen gilt das **4-Agenten-Pipeline-Muster** mit paralleler Verifikation und **Fail-Fast Kill-Switch** (Details in [`docs/MULTI_AGENT_GUIDE.md`](docs/MULTI_AGENT_GUIDE.md)):

1. 🔍 **`researcher` (Read-Only Voranalyse, `Model="flash"`):** Keine Schreibrechte (`enable_write_tools=False`). Analysiert Code & `docs/JOURNAL.md` und übergibt eine Handover-Spec an den `coder`.
2. 🛠️ **`coder` (Branch-Worker, `Model="pro"` / `"inherit"`):** Arbeitet strukturiert Aufgabe nach Aufgabe im eigenen Branch (`feat/<name>` bzw. `bug/<name>`, `Workspace="branch"`), streng nach `AGENTS.md`. Committet ausschließlich im eigenen Branch mit deutschen Commit-Nachrichten. Fachliche Rückfragen ➔ Nutzer; technische Plan-Abweichungen ➔ `researcher`.
3. 🧪 **Parallele Verifikation (`tester` + `security-specialist`):** Starten parallel nach Abschluss des `coder`. Der `tester` läuft tokensparsam (`Model="flash"`), der `security-specialist` läuft **zwingend auf `Model="pro"` / `"inherit"`** (ausdrücklich von der Token-Sparsamkeit ausgenommen!) und prüft mit `security-audit` inkl. `check_downloads.py`.
4. 🛑 **Fail-Fast Kill-Switch & Merge-Freigabe:** Bei Testfehlern bricht das laufende Security-Audit sofort ab (`manage_subagents(Action="kill")`), und der `coder` behebt erst den Fehler. Nach grüner Verifikation fragt der Agent aktiv beim Nutzer nach – erst nach dessen Absegnung führt der Agent den Merge auf `dev` (Sammel-Branch) oder `main`/`master` durch und löscht den erledigten `feat/`-/`bug/`-Branch.
5. 💡 **Modell-Kaskadierung für Routine-Skills:** Einfache Aufgaben & Skills (Tests wie `unit-testing`/`test-ui`/`test-e2e`, `code-quality-linting`, `gitignore-analyzer`, Doku-Skills) werden mit **`flash`** / **`flash_lite`** ausgeführt – **`security-audit` bleibt immer auf High-End (`pro`/`inherit`)**.

---

## 4. Verifikations-Befehle für dieses Repository

```bash
# 1. Security- & Download-Scanner auf dem Repository ausführen:
python3 templates/.agents/skills/security-audit/scripts/check_downloads.py

# 2. YAML-Frontmatter-Konsistenz (name == Ordnername) aller Skills prüfen:
python3 -c "from pathlib import Path; [print(p.parent.name, '->', [l for l in p.read_text().splitlines() if l.startswith('name:')][0]) for p in sorted(Path('templates/.agents/skills').glob('*/SKILL.md'))]"
```
