# Antigravity Grundlagen: Regeln, Skills & Projekt-Konventionen

Dieses Dokument erklärt ausführlich, wie **Google Antigravity** Projekt-Richtlinien (`AGENTS.md`, `GEMINI.md`) und modulare Fähigkeiten (`.agents/skills/`) erkennt, lädt und kombiniert – sowie welche bewährten Konventionen unsere Musterdateien in [`templates/`](../templates/) verankern.

---

## 1. Regeln vs. Skills – das Grundprinzip

In Antigravity werden Anweisungen bewusst in zwei Ebenen getrennt:

| Ebene | Datei / Pfad | Analogie | Wann geladen? | Typischer Inhalt |
| :--- | :--- | :--- | :--- | :--- |
| **Projekt-Regeln (Agent Harness)** | `AGENTS.md` & `GEMINI.md` | **Hausordnung** | Immer aktiv im gesamten Projekt (bzw. Teilordner) | Coding-Standards, Bibliotheks-Whitelist, No-Gos, Git-Workflow, 4-Agenten-Pipeline |
| **Spezial-Fähigkeiten (Skills)** | `.agents/skills/<name>/SKILL.md` | **Werkzeugkasten** | **Progressive Disclosure** (erst bei Bedarf geladen) | Detaillierte Schritt-für-Schritt-Runbooks (z. B. `security-audit`, `unit-testing`, `tech-docs`) |

---

## 2. `AGENTS.md` und `GEMINI.md` im Detail

### Warum genau diese Dateinamen?
- **`AGENTS.md` (Plural, nicht `AGENT.md`):**
  - Antigravity erkennt nativ **`AGENTS.md`** und **`GEMINI.md`**. Eine Datei namens `AGENT.md` (Singular) oder `ANTIGRAVITY.md` wird vom automatischen Scanner **nicht** geladen.
  - Der Plural spiegelt das Multi-Agenten-Paradigma wider: Die Regeln gelten nicht nur für einen einzelnen Chat-Assistenten, sondern für **alle** beteiligten Agenten (`researcher`, `coder`, `tester`, `security-specialist`).
  - Gleichzeitig ist `AGENTS.md` ein offener Standard, der auch von anderen Tools verstanden wird.
- **`GEMINI.md` (Hierarchische Workspace-Regeln):**
  - Antigravity basiert auf Googles Gemini-CLI-Architektur (`~/.gemini/`).
  - **Directory Walking (Hierarchisches Laden):** `GEMINI.md` kann nicht nur im Projekt-Root liegen, sondern auch in beliebigen Unterordnern (z. B. `backend/GEMINI.md`, `frontend/GEMINI.md`). Bearbeitet ein Agent eine Datei in einem Unterordner, sammelt Antigravity automatisch alle Regeln vom aktuellen Ordner bis zum Repository-Root ein und dedupliziert sie.

### Wie wir beide Dateien zusammenspielen lassen
In unseren Projekten nutzen wir beide Vorlagen aus [`templates/`](../templates/) komplementär:
1. **`AGENTS.md`** (aus [`templates/AGENTS.md.template`](../templates/AGENTS.md.template)): Vollständige Haupt-Richtlinie inkl. Projektziel, Phasen, Verzeichnisstruktur, Whitelist, Agent Harness und ausführlichen Rollen-Definitionen für den 4-Agenten-Workflow.
2. **`GEMINI.md`** (aus [`templates/GEMINI.md.template`](../templates/GEMINI.md.template)): Kompakte, hierarchisch geladene Kurzfassung der wichtigsten Leitplanken und Befehle für Antigravity/Gemini CLI (sowie optional zusätzliche `GEMINI.md`-Dateien in Modul-Unterordnern für bereichsspezifische Spezialregeln).

---

## 3. Antigravity Skills & Progressive Disclosure

### Verzeichnisstruktur: 1 Ordner = 1 Skill = 1 `SKILL.md`
Jeder Skill beschreibt nach dem Single Responsibility Principle **genau einen klar abgegrenzten Workflow** und liegt in einem eigenen Unterordner unter `.agents/skills/`:

```text
mein-projekt/
└── .agents/
    └── skills/
        ├── security-audit/
        │   ├── SKILL.md                  # Hauptanleitung mit YAML-Frontmatter
        │   └── scripts/
        │       └── check_downloads.py    # Automatisches Prüfskript
        ├── tech-docs/
        │   └── SKILL.md
        └── unit-testing/
            └── SKILL.md
```

> [!IMPORTANT]
> **Namens-Konsistenz (Pflicht):** Das YAML-Attribut `name:` am Anfang der `SKILL.md` muss **exakt** dem Namen des übergeordneten Skill-Ordners entsprechen (z. B. Ordner `security-audit/` ➔ `name: security-audit`).

### Aufbau einer `SKILL.md`
Jede Skill-Datei beginnt mit einem YAML-Frontmatter aus `name` und `description`:

```markdown
---
name: unit-testing
description: Verbindlicher QA-Skill für den tester-Agenten inkl. Fail-Fast-Gate und docs/unit_test_report.md.
---

# SKILL: Automatisierte Core- & Unit-Tests
...
```

### Warum Progressive Disclosure?
Hätte ein Projekt 12 umfangreiche Skills direkt in der Haupt-Regeldatei stehen, wären dauerhaft über 1.000 Zeilen Kontext belegt – selbst bei trivialen Rückfragen. Das verlangsamt Antworten und verschlechtert die Modell-Fokussierung (*Context Bloat*).

**Die Lösung in Antigravity:**
1. Beim Start liest Antigravity nur `name` und `description` aller Skills als leichtgewichtiges Inhaltsverzeichnis ein.
2. Erst wenn ein Skill tatsächlich benötigt wird, lädt Antigravity den vollständigen Inhalt der passenden `SKILL.md` nach.

### Wie werden Skills aufgerufen?
- **Weg A – Direkter Slash-Command (`/<skill-name>`):** Jeder Skill unter `.agents/skills/<name>/` kann direkt über `/<name>` angesprochen werden (z. B. `/security-audit`, `/unit-testing`, `/tech-docs`).
- **Weg B – Semantische Intent-Erkennung:** Im normalen Chat reicht eine fachliche Formulierung wie *"Führe ein Security-Audit durch"* oder *"Erstelle die technische Doku mit Mermaid-Diagrammen"*. Antigravity erkennt das passende Skill-Frontmatter und lädt das Runbook selbstständig.
- **Globale vs. Projekt-Skills:** Projekt-Skills liegen in `.agents/skills/<name>/SKILL.md` (mit dem Projekt versioniert). Globale Skills für alle Projekte liegen unter `~/.gemini/antigravity/skills/` bzw. `~/.gemini/config/skills/`.

---

## 4. Verbindliche Projekt-Konventionen im Starter-Kit

Alle Vorlagen in [`templates/`](../templates/) erzwingen fünf praxiserprobte Qualitäts- und Sicherheitsstandards:

### 1. Sprachregelung & Puffer-Konvention (`sBuffy` / `iBuffy`)
- **Code-Bezeichner:** Klassen (`PascalCase`), Methoden/Variablen (`snake_case` bzw. `camelCase` je nach Sprache) und Dateinamen strikt auf **Englisch**.
- **Temporäre Puffer & Schleifenzähler:**
  - String-Puffer / temporäre Text-Sammler: **`sBuffy`** (bzw. `sBuffy...` / `sBuffer...`)
  - Integer-Puffer / Schleifen- und Zählvariablen: **`iBuffy`** (bzw. `iBuffy...` / `iBuffer...`)
- **Kommentare, Docstrings & Dokumentation:** Strikt auf **Deutsch** mit Fokus auf das fachliche *Warum* (Architekturentscheidungen statt offensichtlicher Syntax).

### 2. Bibliotheks-Whitelist-Prinzip (Supply-Chain-Schutz)
- Standardbibliotheken der jeweiligen Sprache/Plattform (z. B. Python-Stdlib, `dart:*`, Flutter SDK) sind jederzeit frei nutzbar.
- Externe Drittanbieter-Pakete sind strikt auf die Whitelist (`{{ALLOWED_LIBRARIES}}`) begrenzt.
- Jedes neue Paket erfordert **vorab eine ausdrückliche Nutzer-Freigabe** mit fachlicher Begründung.

### 3. Kontrollierter Git-Workflow, Branch-Steuerung & Merge-Freigabe
- **Sequenziell arbeiten (Aufgabe nach Aufgabe):** Features und Bugfixes werden sauber nacheinander abgearbeitet, damit die Branch-Anzahl klein und übersichtlich bleibt. Ein neuer Branch wird nur eigenständig erstellt, wenn der Nutzer eine **neue Aufgabe** vorgibt.
- **Branch-Modell:** Features unter **`feat/<kurzname>`**, Bugfixes unter **`bug/<kurzname>`** *(Git verbietet `:` und Leerzeichen in Branch-Namen technisch – daher `/` statt `:`)*. **`dev`** dient als dauerhafter Sammel-Branch für neue Features und Bugfixes.
- **Deutsche Commit-Nachrichten mit Präfix:**
  - `feat: <Neues Feature auf Deutsch>`
  - `bugfix: <Behobener Fehler auf Deutsch>`
  - `refactor: <Code-Umbau auf Deutsch>`
  - `docs: <Dokumentations- oder Journal-Änderung>`
  - `test: <Neue oder angepasste Tests>`
  - `chore: <Wartungs- oder Konfigurationsarbeiten>`
- **Merge-Abfrage, Freigabe-Gate & Aufräumen:** Agenten committen ausschließlich im aktuellen Arbeits-Branch. Nach Fertigstellung und Verifikation **fragt der Agent aktiv beim Nutzer nach**, ob auf **`dev` (Sammel-Branch)** oder **`main`/`master`** gemergt werden soll – nach ausdrücklicher Absegnung führt der Agent den Merge durch und löscht den erledigten `feat/`-/`bug/`-Branch (`git branch -d`), während `dev` bestehen bleibt.

### 4. Projekt-Journal (`docs/JOURNAL.md`)
- Zu Beginn jeder Sitzung liest der Agent zuerst `docs/JOURNAL.md`, um sofort den aktuellen Projektstand und getroffene Architekturentscheidungen zu kennen.
- Nach jedem abgeschlossenen Meilenstein wird ein neuer Eintrag **chronologisch ganz oben** ergänzt (siehe Vorlage [`templates/docs/JOURNAL.md.template`](../templates/docs/JOURNAL.md.template)).

### 5. Public-Repo-Datenschutz in Berichten
- In allen generierten Test- und Audit-Berichten (`docs/*_report.md`) sowie Dokumentationen dürfen **niemals persönliche absolute Systempfade** (`/home/<username>/...`, `C:\Users\<username>\...`) oder lokale Benutzernamen erscheinen.
- Stattdessen werden ausschließlich sprechende Komponenten-/Modulnamen (z. B. `ScanRepository`, `UserService`) oder **projektrelative Pfade** (`src/...`, `lib/...`) verwendet.

---

## Weiterführende Dokumente

- ⚡ [**Agenten Cheat Sheet**](AGENT_CHEATSHEET.md) – Prompt-Vorlagen, `@`-Mentions, Slash-Commands & Agent Harness im Alltag.
- 🤖 [**Multi-Agenten-Leitfaden**](MULTI_AGENT_GUIDE.md) – Subagenten, Design Patterns und die 4-Agenten-Pipeline.
- 📦 [**Template- & Skill-Katalog**](TEMPLATES_GUIDE.md) – Platzhalter, Projekt-Setup und Übersicht aller 12 Skills.
