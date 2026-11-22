# Antigravity Starter-Kit & Dokumentation (`agent_suite`)

Kompakter Baukasten mit **wiederverwendbaren Musterdateien** (`AGENTS.md`, `GEMINI.md`, `JOURNAL.md` und 12 produktiven Skills) sowie strukturierter Dokumentation für die Entwicklung mit **Google Antigravity**.

---

## Verzeichnisstruktur

```text
ai_dev_sample/
├── README.md                           # Diese Schnellübersicht
├── AGENTS.md                           # Agent Harness für dieses Repository
├── docs/                               # Ausführliche Dokumentation & Nachschlagewerke
│   ├── ANTIGRAVITY_BASICS.md           # Grundlagen: AGENTS.md, GEMINI.md, Skills & Konventionen
│   ├── AGENT_CHEATSHEET.md             # Spickzettel: Chat-Steuerung, @-Mentions & Slash-Commands
│   ├── MULTI_AGENT_GUIDE.md            # Multi-Agenten-Architektur, Patterns & 4-Agenten-Pipeline
│   ├── TEMPLATES_GUIDE.md              # Detailanleitung zu Platzhaltern, Templates & allen 12 Skills
│   └── JOURNAL.md                      # Chronologisches Projekt-Journal dieses Repositories
└── templates/                          # 1:1 kopierfertige Musterdateien für neue Projekte
    ├── AGENTS.md.template              # Universelle Projekt-Richtlinien & 4-Agenten-Workflow
    ├── GEMINI.md.template              # Hierarchische Workspace-Regeln für Antigravity
    ├── docs/
    │   └── JOURNAL.md.template         # Start-Vorlage für das Projekt-Journal
    └── .agents/
        └── skills/                     # 12 produktive Skills (Progressive Disclosure)
            ├── api-documentation/      # OpenAPI- & Schnittstellen-Doku
            ├── code-quality-linting/   # Statische Analyse, Formatierung & Typprüfung
            ├── code-refactoring/       # Verhaltensbewahrendes SOLID-Refactoring
            ├── gitignore-analyzer/     # Repo-Hygiene & Schutz vor Secret-/Artefakt-Leaks
            ├── performance-profiling/  # Laufzeit-, Speicher- & Frame-Profiling (Messen statt Raten)
            ├── security-audit/         # Deep Security & Supply-Chain-Audit (+ check_downloads.py)
            ├── tech-docs/              # Technische Architektur-Doku mit Mermaid-UML
            ├── test-e2e/               # End-to-End-Pipeline-Tests
            ├── test-ui/                # Headless UI- & State-Machine-Tests
            ├── ui-preview/             # Interaktive High-Res UI-Vorschau (Carousel-Artifact)
            ├── unit-testing/           # Core-/Unit-Tests inkl. Fail-Fast-Gate
            └── user-docs/              # Endbenutzer-Handbuch mit Diagrammen (Zero-CDN)
```

---

## Schnellstart: Neues Projekt in 30 Sekunden aufsetzen

```bash
# 1. Zielordner im neuen Projekt anlegen:
mkdir -p mein_projekt/.agents/skills mein_projekt/docs

# 2. Musterdateien & alle 12 Skills kopieren:
cp templates/AGENTS.md.template mein_projekt/AGENTS.md
cp templates/GEMINI.md.template mein_projekt/GEMINI.md
cp templates/docs/JOURNAL.md.template mein_projekt/docs/JOURNAL.md
cp -r templates/.agents/skills/* mein_projekt/.agents/skills/
```

Anschließend in `AGENTS.md`, `GEMINI.md` und `docs/JOURNAL.md` die Platzhalter (`{{PROJECT_NAME}}`, `{{PROJECT_GOAL}}`, `{{TECH_STACK}}`, `{{ALLOWED_LIBRARIES}}`, `{{TEST_COMMAND}}`, `{{LINT_COMMAND}}`) ausfüllen – fertig.

---

## Kernprinzipien auf einen Blick

- **4-Agenten-Workflow:** `researcher` (Read-Only) ➔ `coder` (eigener Branch) ➔ parallel `tester` + `security-specialist` (mit **Fail-Fast Kill-Switch** bei Testfehlern).
- **Kontrollierter Git-Workflow:** Sequenziell Aufgabe nach Aufgabe in `feat/<name>`- oder `bug/<name>`-Branches (neue Branches nur bei neuer Aufgabe); `dev` als dauerhafter Sammel-Branch; deutsche Commits (`feat:`, `bugfix:`, `refactor:`, `test:`, `docs:`, `chore:`). Nach Fertigstellung fragt der Agent aktiv nach – nach deiner Absegnung mergt er auf `dev` oder `main`/`master` und löscht den erledigten `feat/`-/`bug/`-Branch sauber auf.
- **Konventionen:** Englische Code-Bezeichner, `sBuffy`/`iBuffy` für lokale Puffer/Zähler, deutsche *Warum*-Kommentare, strikte Bibliotheks-Whitelist und keine persönlichen Systempfade in `docs/*_report.md`.

---

## Ausführliche Dokumentation (`docs/`)

| Dokument | Wann lesen? |
| :--- | :--- |
| [**`docs/ANTIGRAVITY_BASICS.md`**](docs/ANTIGRAVITY_BASICS.md) | Wie `AGENTS.md`, `GEMINI.md`, `.agents/skills/` (Progressive Disclosure) und die Projekt-Konventionen im Detail funktionieren. |
| [**`docs/AGENT_CHEATSHEET.md`**](docs/AGENT_CHEATSHEET.md) | Spickzettel für die tägliche Arbeit im Chat: Prompt-Vorlagen, `@`-Mentions, Slash-Commands und Agent Harness. |
| [**`docs/MULTI_AGENT_GUIDE.md`**](docs/MULTI_AGENT_GUIDE.md) | Vertiefung zu Multi-Agenten-Systemen, Design Patterns, `define_subagent` / `invoke_subagent`, Workspace-Modi und der 4-Agenten-Pipeline. |
| [**`docs/TEMPLATES_GUIDE.md`**](docs/TEMPLATES_GUIDE.md) | Vollständige Referenz aller Platzhalter (`{{...}}`), Musterdateien, aller 12 Skills und des `security-audit`-Scanners. |
| [**`docs/JOURNAL.md`**](docs/JOURNAL.md) | Chronologisches Entwicklungs- und Änderungsprotokoll dieses Repositories. |
