# GEMINI.md - Projektrichtlinien für Antigravity / Gemini CLI

> **Projektname:** `agent_suite`  
> **Projektziel / Kernfunktion:** `Zentrales Antigravity-Agent-Suite- und Vorlagen-Repository für Multi-Agenten-Orchestrierung, standardisierte Skills und wiederverwendbare Projekt-Vorlagen`  
> **Tech-Stack:** `{{TECH_STACK}}`  
> **Freigegebene externe Bibliotheken (Whitelist):** `Python-Standardbibliothek (strikt ohne externe Abhängigkeiten)`  
> **Test-Befehl:** `python3 templates/.agents/skills/security-audit/scripts/check_downloads.py`  
> **Lint-Befehl:** `python3 -c "from pathlib import Path; [print(p.parent.name) for p in Path('templates/.agents/skills').glob('*/SKILL.md')]"`  
> **Zweck:** Hierarchisch geladene Workspace-Regeln für Antigravity- und Gemini-Agenten.

---

## 1. Projektziel, Bibliotheken-Whitelist & Journal-Pflicht
- **Projektziel:** Zentrales Antigravity-Agent-Suite- und Vorlagen-Repository für Multi-Agenten-Orchestrierung, standardisierte Skills und wiederverwendbare Projekt-Vorlagen
- **Bibliotheken-Whitelist:** Standardmodule der jeweiligen Sprache/Plattform sind frei nutzbar. Externe Pakete sind strikt auf `Python-Standardbibliothek (strikt ohne externe Abhängigkeiten)` beschränkt. Jedes weitere Drittanbieter-Paket erfordert vorab die ausdrückliche Genehmigung des Nutzers.
- **Projekt-Journal (`docs/JOURNAL.md`):** Zu Beginn jeder Sitzung zuerst `docs/JOURNAL.md` lesen. Jeden abgeschlossenen Schritt und jede Architekturentscheidung chronologisch oben in `docs/JOURNAL.md` eintragen.

---

## 2. Core Agent Harness, Workspace & Public-Repo-Datenschutz
- **Plan-Act-Verify & Test-Zwang:** Erst analysieren, dann isoliert im Branch umsetzen, anschließend zwingend durch automatisierte Tests (`python3 templates/.agents/skills/security-audit/scripts/check_downloads.py`) und Security-Audit verifizieren.
- **Workspace-Richtlinie:** Innerhalb des Projektverzeichnisses dürfen Befehle und Tests frei ausgeführt werden; außerhalb des Workspaces besteht strikte Rückfragepflicht. Berichte und Artefakte liegen unter `docs/`.
- **Kontinuierlich gepflegte `.gitignore` (Skill: `.agents/skills/gitignore-analyzer/SKILL.md`, `Model="flash_lite"`):** Die `.gitignore` wird laufend aktuell gehalten (insbesondere vor Commits oder bei neuen Artefakten), sodass **Build-Dateien** (`build/`, `dist/`, `target/`, `out/`, `.dart_tool/`, `__pycache__/`), **IDE-Verzeichnisse** (`.idea/`, `.vscode/`, `*.iml`, `*.code-workspace`), Caches sowie Secrets (`.env`, `*.pem`, `*.key`) zuverlässig von Git ausgenommen bleiben.
- **Datenschutz in Berichten (`docs/*_report.md`):** Keine persönlichen Systempfade (`/home/<username>/...` oder `C:\Users\<username>\...`) in Berichten oder Dokumentationen verwenden; nutze Komponentenbezeichner oder projektrelative Pfade.
- **Absolute No-Gos:** Keine Tests löschen/deaktivieren, keine Hardcoded Secrets/API-Keys/Logins im Code, keine ungefragten Downloads oder Installationen, **kein eigenmächtiger Merge auf `dev`, `main` oder `master`** (Agent fragt nach Abschluss aktiv nach – Merge erst nach ausdrücklicher Nutzer-Absegnung!).

---

## 3. Programmier-, Namens-, Git- & Clean-Code-Standards (`sBuffy` / `iBuffy`)
- **Englische Bezeichner:** Klassen (`PascalCase`), Methoden/Funktionen/Variablen (`snake_case` bzw. sprachüblich `camelCase` je nach Sprache) und Konstanten (`UPPER_SNAKE_CASE`) auf **Englisch** benennen.
- **Buffer- & Zählvariablen (`sBuffy` / `iBuffy`):** Temporäre String-Puffer verbindlich mit `sBuffy` (oder `sBuffy...` / `sBuffer...`) und Integer-Puffer/Schleifenzähler verbindlich mit `iBuffy` (oder `iBuffy...` / `iBuffer...`) benennen.
- **Deutsche Kommentare & Docstrings:** Kurz, präzise und auf **Deutsch** – Fokus auf das fachliche *Warum*, nicht auf triviale Syntax.
- **Git-Workflow, Branch-Steuerung & Deutsche Commit-Nachrichten:**
  - **Sequenziell arbeiten (Feature nach Feature):** Immer eine Aufgabe nach der anderen abschließen; neue Branches nur eigenständig erstellen, wenn der Nutzer eine **neue Aufgabe** vorgibt.
  - **Branch-Modell:** Features als `feat/<kurzname>`, Bugfixes als `bug/<kurzname>` (Git erlaubt kein `:` in Branch-Namen); **`dev`** dient als dauerhafter Sammel-Branch für neue Features und Bugfixes.
  - **Merge-Freigabe & Aufräumen:** Ausschließlich im aktuellen Arbeits-Branch committen; nach Fertigstellung **aktiv beim Nutzer nachfragen**, ob auf `dev` (Sammel-Branch) oder `main`/`master` gemergt werden soll – nach Absegnung führt der Agent den Merge durch und löscht den erledigten `feat/`-/`bug/`-Branch (`git branch -d`).
  - Alle Commit-Nachrichten werden **auf Deutsch** mit Präfix verfasst: `feat: <Neues Feature auf Deutsch>`, `bugfix: <Behobener Fehler auf Deutsch>`, `refactor: <Umbau auf Deutsch>`, `test: <Tests auf Deutsch>`, `docs: <Doku auf Deutsch>`, `chore: <Wartung auf Deutsch>`.
- **Clean Code & OOP:** Single Responsibility Principle (SRP), Kapselung, keine Magic Numbers und durchgängige Typisierung.

---

## 4. Verbindlicher 4-Agenten-Workflow & Modell-Kaskadierung
1. **`researcher` (Read-Only, `Model="flash"`):** Analysiert Code, `docs/JOURNAL.md` & Abhängigkeiten und erstellt das Übergabe-Konzept (Handover-Spec) für den `coder`.
2. **`coder` (Eigener Branch `feat/<name>` / `bug/<name>`, `Model="pro"` / `"inherit"`):** Arbeitet eine Aufgabe nach der anderen im isolierten Branch ab und committet ausschließlich dort mit deutschen Commit-Nachrichten (`feat: ...`, `bugfix: ...`). Nach erfolgreicher Verifikation fragt der Agent aktiv nach, ob auf `dev` (Sammel-Branch) oder `main`/`master` gemergt werden soll (nach Absegnung Merge + Löschen des erledigten `feat/`-/`bug/`-Branches).
   - **Fachliche Rückfragen** ➔ Direkt an den **Nutzer (User)**.
   - **Technische Abweichung vom Konzept** ➔ Rückfrage nach einer Alternative an den **`researcher`** (`send_message`).
   - **Nach Fertigstellung** ➔ Paralleler Start von **`tester`** UND **`security-specialist`**.
3. **`tester` (`Model="flash"`, Skills: `unit-testing`, `test-ui`, `test-e2e`):** Führt `python3 templates/.agents/skills/security-audit/scripts/check_downloads.py` tokensparsam aus und liefert das Testergebnis zurück. **Fail-Fast-Regel:** Bei einem Testfehler wird der parallel laufende `security-specialist` **sofort abgebrochen (`kill`)** und der Fehler direkt an den `coder` zurückgespielt.
4. **`security-specialist` (Read-Only, zwingend `Model="pro"` / `"inherit"` – KEIN Spar-Modell!, Skill: `security-audit`):** Führt `check_downloads.py` und das Voll-Audit durch (Supply-Chain/Libraries, lückenlose Tabelle aller Downloads/Installationen mit Was/Woher/Wohin, Secrets, SQL-/Prompt-/Command-Injection sowie API-Angriffsvektoren).
- **Token-Sparsamkeit bei Routine-Skills:** Einfache Aufgaben und Skills (`unit-testing`, `test-ui`, `test-e2e`, `ui-preview`, `code-quality-linting`, `gitignore-analyzer`, `tech-docs`, `user-docs`, `api-documentation`) laufen auf **`flash`** bzw. **`flash_lite`** – **`security-audit` ist davon ausdrücklich ausgenommen**.
