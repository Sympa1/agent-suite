# Agenten Cheat Sheet: Chat-Steuerung & Agent Harness

Kompaktes Nachschlagewerk für die tägliche Arbeit mit **Google Antigravity**. Es zeigt, wie Agenten und Subagenten im Chat gesteuert werden und wie das **Agent Harness** über [`AGENTS.md`](../templates/AGENTS.md.template) und [`.agents/skills/`](../templates/.agents/skills/) zusammenspielt.

---

## 1. Agenten natürlichsprachlich im Chat steuern

Du musst keine internen Tool-Namen auswendig lernen – Antigravity übersetzt natürliche Formulierungen direkt in Subagenten-Aufrufe, Branch-Sandboxes und Skill-Aktivierungen:

| Ziel / Szenario | Prompt-Vorlage für den Chat | Was im Hintergrund passiert |
| :--- | :--- | :--- |
| **Recherche auslagern**<br>*(Kontext sauber halten)* | *"Nutze einen **Research-Subagenten**, um herauszufinden, wo überall `ScanRepository` aufgerufen wird, und gib mir nur die Zusammenfassung."* | Startet einen Read-Only-Subagenten (`research`), der Dateien durchsucht, ohne deinen Haupt-Chat mit Code-Auszügen zu überladen. |
| **Gefahrlos im Branch bauen**<br>*(Sandbox-Modus)* | *"Starte einen **Coder-Agenten in einem eigenen Branch**, der das neue Feature implementiert und alle Tests ausführt. Melde dich erst, wenn alle Tests grün sind."* | Nutzt `invoke_subagent` mit `Workspace="branch"`. Dein Hauptverzeichnis bleibt bis zur Prüfung unberührt. |
| **Neuen Spezialisten definieren**<br>*(Ad-hoc Rolle)* | *"Definiere einen **Security-Auditor-Agenten** (nur Leserechte), der unseren Code mit dem `security-audit`-Skill prüft, und führe ihn aus."* | Ruft `define_subagent` mit maßgeschneidertem System-Prompt (`EnableWriteTools=False`) auf und startet ihn. |
| **Parallele Verifikation**<br>*(QA + Security gleichzeitig)* | *"Starte **parallel** den `tester`-Agenten für alle Unit-Tests und den `security-specialist` für das Security-Audit. Bei einem Testfehler brich das Audit sofort ab."* | Beide Subagenten laufen gleichzeitig im Hintergrund; bei Testfehler greift der Fail-Fast Kill-Switch (`manage_subagents`). |
| **Vier-Augen-Prinzip**<br>*(Generator & Prüfer)* | *"Implementiere die Änderung im Branch und lass sie danach von einem **separaten Reviewer-Agenten** streng gegen unsere `AGENTS.md` prüfen."* | Trennt Implementierung und Prüfung und verhindert Betriebsblindheit (*Confirmation Bias*). |

---

## 2. Kurz-Kommandos & Steuerzeichen im Chat

### `@`-Mentions (Kontext gezielt setzen)
- `@src/service.py` oder `@lib/core/engine.dart` ➔ Lenkt den Fokus gezielt auf genau diese Datei.
- `@AGENTS.md` ➔ Ruft die Projekt-Richtlinien explizit in den Fokus.
- `@docs/JOURNAL.md` ➔ Verweist direkt auf den letzten Entwicklungsstand.
- `@terminal` ➔ Übergibt die aktuelle Terminal-Ausgabe (z. B. Fehlermeldungen oder Stack-Traces) an den Agenten.

### System-Slash-Commands (`/`)
- `/plan` ➔ Erst detaillierten Architektur- und Umsetzungsplan erstellen, bevor Code geändert wird.
- `/goal` ➔ Hartnäckiger autonomer Modus für größere Aufgaben, bis das Ziel vollständig verifiziert ist.
- `/teamwork` ➔ Startet ein autonomes Multi-Agenten-Team für größere, parallelisierbare Vorhaben.
- `/schedule` ➔ Plant wiederkehrende Aufgaben oder Timer.
- `/browser` ➔ Aktiviert browsergestützte Recherche- und Testwerkzeuge.
- `/compact` ➔ Fasst einen langen Chat-Verlauf zusammen, um Kontextfenster freizugeben.

### Skill-Slash-Commands (`/<skill-name>`)
Jeder Skill unter `.agents/skills/<name>/SKILL.md` steht direkt als Befehl zur Verfügung, z. B.:
- `/unit-testing`, `/test-ui`, `/test-e2e`
- `/security-audit`, `/gitignore-analyzer`
- `/code-quality-linting`, `/code-refactoring`, `/performance-profiling`
- `/tech-docs`, `/user-docs`, `/api-documentation`, `/ui-preview`

---

## 3. Das Agent Harness (Zusammenspiel der Schichten)

> [!IMPORTANT]
> **Was ist ein „Agent Harness“?**
> Ein **Agent Harness** ist das strukturelle „Sicherheitsgeschirr“ aus verbindlichen Leitplanken, Berechtigungen, Prüfprotokollen und On-Demand-Werkzeugen, das ein Sprachmodell kontrolliert, reproduzierbar und sicher arbeiten lässt.

```mermaid
flowchart LR
    subgraph Harness["Das Agent Harness (Gesamtsystem)"]
        direction TB
        A["AGENTS.md & GEMINI.md<br/>(Dauerhafte Leitplanken, Whitelist,<br/>Konventionen & 4-Agenten-Workflow)"]
        B[".agents/skills/*/SKILL.md<br/>(12 On-Demand Runbooks & Prüfskripte)"]
        C["Sandbox & Workspace-Modi<br/>(Read-Only-Schutz & Branch-Isolation)"]
    end

    Harness --> Lead["Hauptagent (Orchestrator)"]
    Lead -->|"1. Voranalyse"| Sub1["researcher (Read-Only)"]
    Sub1 -->|"Handover-Spec"| Sub2["coder (Branch-Worker)"]
    Sub2 -.->|"Fachliche Frage"| User["Nutzer"]
    Sub2 <-->|"Technische Alternative"| Sub1
    Sub2 -->|"Parallel-Start"| Sub3["tester (QA & Tests)"]
    Sub2 -->|"Parallel-Start"| Sub4["security-specialist (Security-Audit)"]
    Sub3 -.->|"Testfehler: Kill-Switch"| Sub4
```

### Klare Trennung der Zuständigkeiten
1. **Direkt in `AGENTS.md` / `GEMINI.md`:** Unverhandelbare Regeln (No-Gos, Bibliotheks-Whitelist, `sBuffy`/`iBuffy`, Git-Disziplin, `docs/JOURNAL.md`, 4-Agenten-Rollen).
2. **In `.agents/skills/<name>/SKILL.md`:** Detaillierte Schritt-für-Schritt-Runbooks, Berichts-Templates und Hilfsskripte (`check_downloads.py`), die nur bei Bedarf geladen werden.
3. **In Plattform-Settings & Sandbox:** Technische Rechte, Branch-Isolation (`Workspace="branch"`) und Freigabegrenzen außerhalb des Projektverzeichnisses.

---

## 4. Ablauf der 4-Agenten-Pipeline auf einen Blick

```mermaid
sequenceDiagram
    autonumber
    participant User as Nutzer
    participant Lead as Orchestrator (Lead)
    participant Res as researcher (Read-Only)
    participant Coder as coder (Branch-Worker)
    participant Tester as tester (Unit/UI/E2E)
    participant Sec as security-specialist (Audit)

    User->>Lead: Feature-Auftrag / Refactoring
    Lead->>Res: 1. Codebasis & JOURNAL.md analysieren
    Res-->>Lead: Strukturierte Handover-Spec
    Lead->>Coder: 2. Im eigenen Branch umsetzen (streng nach AGENTS.md)

    opt Fachliche Unklarheit oder neues Paket nötig
        Coder->>User: Rückfrage direkt an den Nutzer
        User-->>Coder: Klärung / Freigabe
    end
    opt Technische Abweichung vom Plan nötig
        Coder->>Res: Rückfrage nach technischer Alternative (send_message)
        Res-->>Coder: Abgestimmte Alternative
    end

    Coder-->>Lead: Implementierung & deutscher Commit im Branch fertig

    par 3. Parallele Verifikation
        Lead->>Tester: Führe Tests aus (unit-testing / test-ui / test-e2e)
    and
        Lead->>Sec: Führe Security-Audit aus (security-audit + check_downloads.py)
    end

    alt Tester findet Fehler (Fail-Fast Kill-Switch)
        Tester-->>Lead: Test fehlgeschlagen (Fehlerbericht)
        Lead->>Sec: Sofortiger Abbruch (manage_subagents Action="kill")
        Lead->>Coder: Behebe Fehler im Branch
    else Tests grün & Security-Audit PASSED
        Tester-->>Lead: Alle Tests grün (docs/unit_test_report.md)
        Sec-->>Lead: Audit PASSED (docs/security_audit_report.md)
        Lead-->>User: Verifiziert im Branch – auf dev (Sammel-Branch) oder main mergen?
        opt Nutzer segnet Merge ab
            User-->>Lead: Ja, bitte auf dev / main mergen
            Lead->>Lead: Merge durchführen & erledigten feat/bug-Branch löschen (git branch -d)
        end
    end
```

---

## 5. Dateinamen-Spickzettel für Antigravity

| Datei / Pfad | Automatische Erkennung | Rolle im Projekt |
| :--- | :--- | :--- |
| **`AGENTS.md`** *(Plural)* | Nativ durch Antigravity | Haupt-Richtlinie: Projektziel, Whitelist, Coding-Standards, 4-Agenten-Workflow. |
| **`GEMINI.md`** | Nativ & hierarchisch (Root + Unterordner) | Workspace- und Teilbereichsregeln (z. B. `backend/GEMINI.md`). |
| **`.agents/skills/<name>/SKILL.md`** | Nativ per Progressive Disclosure & `/<name>` | Ausgelagerte Spezial-Workflows (`name:` im YAML muss dem Ordnernamen entsprechen). |
| **`docs/JOURNAL.md`** | Über `AGENTS.md`-Pflicht bei Session-Start | Chronologisches Gedächtnis über Meilensteine, Architektur und offene Punkte. |
| **`docs/*_report.md`** | Erzeugt durch `tester` & `security-specialist` | Versionierbare QA- & Audit-Berichte ohne persönliche Systempfade. |
