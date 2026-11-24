# Projekt-Journal (`ai_dev_sample`)

> **Zweck dieser Datei:**
> Chronologisches Entwicklungs-, Architektur- und Entscheidungsprotokoll für das Repository `ai_dev_sample`.
> Neue Einträge werden verbindlich **ganz oben** (neueste zuerst) eingefügt.

---

## [2026-11-24] – Verifikations-Pipeline angepasst: Automatischer Unit-Test & manuelle E2E-/Audit-Gates zur Token-Schonung
- **Durchgeführte Änderungen:**
  - **Automatischer Unit-Test nach Feature-Abschluss (`AGENTS.md` §6.1–6.3, `GEMINI.md` §2, §4):** Nach Fertigstellung eines Features oder Bugfixes durch den `coder` wird standardmäßig und automatisch ausschließlich der **Unit-Test** durch den `tester`-Agenten (`Model="flash"`) ausgeführt.
  - **Manuelle Trigger für E2E-Tests & Security-Audit:** **End-to-End-Tests** (`test-e2e` / `test-ui`) sowie das **Security-Audit** (`security-specialist`, zwingend `Model="pro"` / `"inherit"`) werden zur massiven Schonung von Token-Kontingenten und Laufzeit **nicht mehr automatisch**, sondern **nur noch manuell auf ausdrücklichen Wunsch des Nutzers** getriggert (z. B. vor Releases oder größeren Architektur-Änderungen).
  - **Definition of Done angepasst:** Ein Feature gilt als verifiziert, wenn der automatisierte Unit-Test mit Exit-Code 0 bestanden hat; E2E und Security-Audit sind optionale manuelle Release-Gates.
- **Architekturentscheidungen (Warum):** Vermeidung unnötigen Tokenverbrauchs und hoher Latenzen bei iterativer Feature-Entwicklung, während die strikte Modell-Kaskadierung (`tester` auf `flash`, `security-specialist` auf `pro`/`inherit`) und die Sicherheitsprüfung für manuelle Freigaben vollumfänglich erhalten bleiben.
- **Verifikation:** Template- und Regeldiff geprüft, Frontmatter-Konsistenz aller 12 Skills verifiziert.

## [2026-11-22 06:50] – Kontinuierliche `.gitignore`-Pflege (inkl. Build- & IDE-Ausschlüssen) in `GEMINI.md.template` & `gitignore-analyzer` ergänzt
- **Durchgeführte Änderungen:**
  - `templates/GEMINI.md.template` um die verbindliche Regel zur kontinuierlichen `.gitignore`-Pflege über den Skill `gitignore-analyzer` (`Model="flash_lite"`) inkl. Ausschluss von Build-Dateien und IDE-Verzeichnissen erweitert.
  - `templates/.agents/skills/gitignore-analyzer/SKILL.md` um einen dedizierten Block für IDE-Verzeichnisse (`.idea/`, `.vscode/`, `*.iml`, `*.code-workspace`) sowie Flutter/Dart-Build-Artefakte (`.dart_tool/`, `out/`) ergänzt.
- **Architekturentscheidungen (Warum):** Stellt sicher, dass Build-Artefakte und lokale IDE-Konfigurationen in allen künftigen Projekten gar nicht erst versehentlich committet werden.
- **Verifikation:** `check_downloads.py` PASSED, YAML-Frontmatter- und Link-Prüfung bestanden.

---

## [2026-11-22 06:48] – `dev` als Sammel-Branch & automatisches Aufräumen gemergter `feat/`-/`bug/`-Branches ergänzt
- **Durchgeführte Änderungen:**
  - `templates/AGENTS.md.template`, `templates/GEMINI.md.template`, Root-`AGENTS.md`, `README.md` sowie `docs/` (`ANTIGRAVITY_BASICS.md`, `MULTI_AGENT_GUIDE.md`) um den dauerhaften Sammel-Branch `dev` ergänzt:
    - Nach Fertigstellung einer Aufgabe fragt der Agent aktiv, ob auf `dev` (Sammel-Branch) oder `main`/`master` gemergt werden soll.
    - Nach Freigabe führt der Agent den Merge auf den gewählten Ziel-Branch durch und löscht den erledigten `feat/`- bzw. `bug/`-Branch sauber (`git branch -d`), während `dev` dauerhaft bestehen bleibt.
- **Architekturentscheidungen (Warum):** Hält die Branch-Liste automatisch sauber und spiegelt den realen Integrations-Workflow (`feat/` & `bug/` ➔ `dev` ➔ `main`/`master`) exakt wider.
- **Verifikation:** `check_downloads.py` PASSED, YAML-Frontmatter- und Link-Prüfung bestanden.

---

## [2026-11-22 06:46] – Kontrollierter Git-Workflow (`feat/` & `bug/` Branches, sequenzielles Arbeiten, Merge nach Absegnung) verankert
- **Durchgeführte Änderungen:**
  - `templates/AGENTS.md.template`, `templates/GEMINI.md.template`, Root-`AGENTS.md`, `README.md` sowie `docs/` (`ANTIGRAVITY_BASICS.md`, `AGENT_CHEATSHEET.md`, `MULTI_AGENT_GUIDE.md`) auf den neuen Git-Workflow umgestellt:
    - Strukturiertes, sequenzielles Arbeiten (eine Aufgabe / ein Feature nach dem anderen).
    - Neue Branches werden nur eigenständig erstellt, wenn der Nutzer eine neue Aufgabe vergibt.
    - Verbindliche Branch-Namen: `feat/<kurzname>` für Features, `bug/<kurzname>` für Bugfixes (da Git `:` und Leerzeichen in Branch-Namen technisch verbietet).
    - Aktive Merge-Abfrage nach Fertigstellung: erst nach ausdrücklicher Absegnung durch den Nutzer führt der Agent den Merge auf `main`/`master` durch.
- **Architekturentscheidungen (Warum):** Hält die Anzahl aktiver Feature- und Bugfix-Branches jederzeit überschaubar und gibt dem Nutzer volle Kontrolle, während nach Freigabe der Merge komfortabel durch den Agenten erledigt werden kann.
- **Verifikation:** `check_downloads.py` PASSED, YAML-Frontmatter- und Link-Prüfung bestanden.

---

## [2026-11-21 16:31] – Skill `ui-preview` um `docs/img/` & `docs/UI_PREVIEW.md` erweitert und in Zielprojekte verteilt
- **Durchgeführte Änderungen:**
  - `templates/.agents/skills/ui-preview/SKILL.md` erweitert: Screenshots werden dauerhaft unter `docs/img/` abgelegt und in `docs/UI_PREVIEW.md` mit relativen Pfaden (`img/...`) samt deutscher Beschreibung jedes Screens dokumentiert – zusätzlich zum interaktiven Antigravity-Karussell-Artifact (`ui_preview_walkthrough.md`).
  - Den erweiterten Skill `ui-preview` direkt in `/workspace/scanning-app/.agents/skills/ui-preview/` und `/workspace/mtg-hub/.agents/skills/ui-preview/` verteilt.
- **Architekturentscheidungen (Warum):** Neben der flüchtigen interaktiven Chat-Vorschau bleiben aktuelle Screenshots und Screen-Erklärungen versionierbar und direkt auf GitHub lesbar im jeweiligen Projekt-Repo erhalten.
- **Verifikation:** `check_downloads.py` PASSED, YAML-Frontmatter-Prüfung (12/12 Skills) und Link-Prüfung bestanden.

---

## [2026-11-21 16:26] – Neuen Skill `ui-preview` für interaktive App-Vorschauen (Carousel-Artifact) hinzugefügt
- **Durchgeführte Änderungen:**
  - Neuen wiederverwendbaren Skill `templates/.agents/skills/ui-preview/SKILL.md` angelegt: rendert echte High-Res-Screenshots der Anwendung (Flutter Golden-Test, Qt/PySide6 Offscreen, Web Headless), kopiert die PNGs ins Antigravity-Artifact-Verzeichnis, räumt temporäre Dateien aus dem Repo auf und erstellt das interaktive Carousel-Artifact `ui_preview_walkthrough.md` (`UserFacing=True`, Previous/Next-Navigation).
  - Verweise und Skill-Anzahl (12 Skills) in `README.md`, `AGENTS.md`, `templates/AGENTS.md.template`, `templates/GEMINI.md.template`, `templates/docs/JOURNAL.md.template` und `docs/` aktualisiert.
- **Architekturentscheidungen (Warum):** Standardisiert das visuell ansprechende Antigravity-Vorschau-Walkthrough-Format (Karussell + TIP-Box + knappe Chat-Zusammenfassung) für alle künftigen Projekte.
- **Verifikation:** `check_downloads.py` PASSED, YAML-Frontmatter-Prüfung (12/12 Skills) und Link-Prüfung bestanden.

---

## [2026-11-21 14:53] – Verbindliche Modell-Kaskadierung (Token-Sparsamkeit) in `AGENTS.md` & Templates verankert
- **Durchgeführte Änderungen:**
  - `templates/AGENTS.md.template` um Abschnitt `6.2 Modell-Kaskadierung & Token-Sparsamkeit` sowie explizite `Model`-Vorgaben je Rolle erweitert (`flash_lite`/`flash` für einfache Skills, `researcher` und `tester` inkl. Unit-/UI-/E2E-Tests; `pro`/`inherit` für `coder` und **ausdrücklich für `security-specialist` / `security-audit`**).
  - `templates/GEMINI.md.template`, Root-`AGENTS.md` und `docs/MULTI_AGENT_GUIDE.md` konsistent angepasst.
- **Architekturentscheidungen (Warum):** Routineaufgaben und Testläufe (`unit-testing`, `test-ui`, `test-e2e`, Linting, `.gitignore`, Doku) verbrauchen auf High-End-Modellen unnötig viele Tokens, obwohl nur Befehle ausgeführt und Ergebnisse zurückgeliefert werden; das Security-Audit bleibt bewusst auf maximaler Modellqualität, um keine subtilen Schwachstellen zu übersehen.
- **Verifikation:** `check_downloads.py` PASSED, YAML-Frontmatter- und Link-Prüfung bestanden.

---

## [2026-11-21 09:42] – Neuen Skill `performance-profiling` hinzugefügt
- **Durchgeführte Änderungen:**
  - Neuen wiederverwendbaren Skill `templates/.agents/skills/performance-profiling/SKILL.md` angelegt (4-Phasen-Profiling-Workflow nach dem Prinzip „Messen statt Raten“, Sprachbeispiele für Python & Flutter/Dart, verbindliches Bericht-Template `docs/performance_report.md` ohne persönliche Systempfade).
  - Verweise und Skill-Anzahl (11 Skills) in `README.md`, `AGENTS.md`, `templates/AGENTS.md.template`, `templates/docs/JOURNAL.md.template` und `docs/` aktualisiert.
- **Architekturentscheidungen (Warum):** Strukturierte Baseline- und Vorher/Nachher-Messungen verhindern blinde Mikro-Optimierungen und passen ideal zu rechen- und UI-intensiven Apps.
- **Verifikation:** `check_downloads.py` PASSED, YAML-Frontmatter-Prüfung (11/11 Skills) und Link-Prüfung bestanden.

---

## [2026-11-21 09:35] – Skill `database-migration` entfernt
- **Durchgeführte Änderungen:**
  - `templates/.agents/skills/database-migration/` (inkl. `scripts/backup.sh`) auf Nutzerwunsch entfernt.
  - Verweise und Skill-Anzahl (10 Skills) in `README.md`, `AGENTS.md`, `templates/AGENTS.md.template`, `templates/docs/JOURNAL.md.template` sowie `docs/` aktualisiert.
- **Architekturentscheidungen (Warum):** Das Vorlagen-Set soll ausschließlich tatsächlich genutzte Skills enthalten.
- **Verifikation:** `check_downloads.py` PASSED, YAML-Frontmatter-Prüfung (10/10 Skills) und Link-Prüfung bestanden.

---

## [2026-11-21 09:27] – Großes Aufräumen: Fokus auf Antigravity-Templates, zentrale `docs/` & Entfernung aller Claude-Bestandteile
- **Durchgeführte Änderungen:**
  - **Claude-Bestandteile vollständig entfernt:** `muster_projekt_claude/`, `agents/claude/`, `sample_data/claude/`, `template_data/claude/` sowie sämtliche Claude-Code-/Anthropic-Referenzen in Dokumentation und Richtlinien gelöscht.
  - **Redundante Beispiel- und Demo-Ordner bereinigt:** `sample_data/`, `muster_projekt_agy/`, `agents/` und `template_data/` aufgelöst und durch eine klare Zwei-Ordner-Struktur (`docs/` + `templates/`) ersetzt.
  - **Wiederverwendbare Musterdateien unter `templates/` vereinheitlicht (1:1-Abgleich mit `mtg-hub` und `scanning-app`):**
    - `templates/AGENTS.md.template` (aktualisiert auf alle 11 Skills und sprachübergreifende Namenshinweise), `templates/GEMINI.md.template` und neu `templates/docs/JOURNAL.md.template`.
    - `templates/.agents/skills/` konsolidiert auf exakt die 11 produktiv genutzten Skills (`api-documentation`, `code-quality-linting`, `code-refactoring`, `database-migration` inkl. `scripts/backup.sh`, `gitignore-analyzer`, `security-audit` inkl. `scripts/check_downloads.py`, `tech-docs`, `test-e2e`, `test-ui`, `unit-testing`, `user-docs`).
  - **Dokumentation neu strukturiert & Public-Repo-Datenschutz hergestellt:**
    - `README.md` auf eine kompakte Schnellübersicht mit Kopier-Schnellstart und Verweisen nach `docs/` verschlankt.
    - Alle ausführlichen Erklärungen sauber in `docs/` gebündelt (`ANTIGRAVITY_BASICS.md`, `AGENT_CHEATSHEET.md`, `MULTI_AGENT_GUIDE.md`, `TEMPLATES_GUIDE.md`, `JOURNAL.md`).
    - Alle hartcodierten absoluten Entwicklerpfade (`/home/...`) entfernt und durch projektrelative Markdown-Links ersetzt.
    - Root-`AGENTS.md` auf die bereinigte Repository-Struktur aktualisiert.
- **Architekturentscheidungen (Warum):**
  - Klare Trennung zwischen „Nachschlagen“ (`docs/`) und „1:1 in neue Projekte kopieren“ (`templates/`), sodass jedes neue Projekt ohne manuelles Zusammensuchen aus mehreren Ordnern sofort mit demselben Antigravity-Standard starten kann.
  - Verzicht auf redundante Demo-Projekte und doppelte Regeldateien (`GEMINI.md` neben `GEMINI.md.template`, `AGENTS_WEB.md.template`), um Konfigurationsdrift zu vermeiden.
- **Verifikation:**
  - `check_downloads.py` auf dem Repository ausgeführt (0 Sicherheits- oder Download-Befunde).
  - `bash -n templates/.agents/skills/database-migration/scripts/backup.sh` fehlerfrei.
  - YAML-Frontmatter-Prüfung aller 11 Skills (`name:` == Ordnername) bestanden; 0 Claude-Referenzen und 0 absolute Entwicklerpfade im gesamten Repository.
- **Offene Punkte / Nächste Schritte:**
  - Manueller Review und Merge des Branches `refactor/cleanup-docs-and-antigravity-templates` auf `master` durch den Nutzer.
