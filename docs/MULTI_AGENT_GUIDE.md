# Multi-Agenten-Systeme (MAS) mit Google Antigravity

Ausführlicher Architektur- und Praxis-Leitfaden für die arbeitsteilige Entwicklung mit mehreren spezialisierten KI-Agenten in **Google Antigravity**.

---

## 1. Warum Multi-Agenten statt Einzel-Agent?

Arbeitet ein einzelner Chat-Agent lange an einer komplexen Aufgabe, verliert er den Fokus oder übersieht eigene Fehler. Die **Bauleiter-Analogie** bringt das Prinzip auf den Punkt:
- **Einzelkämpfer:** Eine Person plant, baut, verkabelt und nimmt gleichzeitig ab – Details gehen im „Baustaub“ unter.
- **Multi-Agenten-Team:** Ein **Orchestrator (Lead)** zerlegt die Aufgabe, ein **Researcher** analysiert den Bestand, ein **Coder** baut isoliert im Branch, und unabhängige **Prüfer (`tester` + `security-specialist`)** nehmen das Ergebnis ab.

### Die 4 Kernprobleme eines Einzel-Agenten und ihre Lösung

| Problem beim Einzel-Agenten | Lösung im Agenten-Team | Praktischer Effekt |
| :--- | :--- | :--- |
| **Context Bloat (Vergesslichkeit)** | **Context Isolation** | Ein Read-Only-Researcher liest viele Dateien und liefert nur eine kompakte Handover-Spec zurück. |
| **Confirmation Bias (Betriebsblindheit)** | **Vier-Augen-Prinzip** | Unabhängige `tester`- und `security-specialist`-Agenten prüfen den fremden Code unvoreingenommen. |
| **Aufgaben-Überlastung** | **Separation of Concerns** | Klare Rollentrennung zwischen Analyse, Implementierung, Tests und Sicherheitsprüfung. |
| **Hohe Latenz & Kosten** | **Modell-Kaskadierung** | Schnelle Modelle (`flash` / `flash_lite`) für Suche und Filterung, starke Modelle (`pro`) für Architektur und Logik. |

---

## 2. Die 5 grundlegenden Multi-Agenten-Muster

```mermaid
flowchart TD
    subgraph P1["1. Prompt Chaining"]
        A1["Agent A (Analyse)"] --> A2["Agent B (Implementierung)"] --> A3["Agent C (Tests)"]
    end

    subgraph P2["2. Orchestrator-Worker"]
        O["Orchestrator (Lead)"]
        O --> W1["Worker 1 (Modul A)"]
        O --> W2["Worker 2 (Modul B)"]
        O --> W3["Worker 3 (Doku)"]
        W1 & W2 & W3 --> O
    end

    subgraph P3["3. Evaluator-Optimizer"]
        G["Generator (Coder)"] <--> E["Evaluator (Tester / Auditor)"]
    end
```

1. **Prompt Chaining (Fließband):** Der strukturierte Output von Agent 1 (z. B. Handover-Spec) ist der Input für Agent 2.
2. **Routing / Triage:** Eingehende Aufgaben werden klassifiziert und an den passenden Spezialisten delegiert.
3. **Parallelization:** Unabhängige Aufgaben (z. B. `tester` und `security-specialist`) laufen zeitgleich.
4. **Orchestrator-Workers:** Ein Lead-Agent zerlegt eine Gesamtaufgabe, koordiniert Subagenten und führt Ergebnisse zusammen.
5. **Evaluator-Optimizer:** Ein Prüfer-Agent testet oder auditiert das Ergebnis und gibt bei Befunden gezieltes Feedback an den Entwickler-Agenten zurück.

---

## 3. Native Multi-Agenten-Architektur in Google Antigravity

Google Antigravity verankert Multi-Agenten-Orchestrierung direkt als native Plattform-Werkzeuge:

```mermaid
graph TD
    Lead["Lead Agent (Orchestrator)"]

    subgraph Native["Natives Subagenten-Ökosystem"]
        Define["define_subagent<br/>(Neue Spezialisten definieren)"]
        Invoke["invoke_subagent<br/>(Subagenten asynchron starten)"]
        Manage["manage_subagents<br/>(Status prüfen, Kill-Switch)"]
        Msg["send_message<br/>(Direkte Kommunikation)"]
    end

    Lead --> Define
    Lead --> Invoke
    Lead --> Manage
    Lead --> Msg

    Invoke --> Sub1["researcher (Read-Only Voranalyse)"]
    Define --> Sub2["coder (Branch-Sandbox)"]
    Define --> Sub3["tester (QA & Fail-Fast)"]
    Define --> Sub4["security-specialist (Read-Only Audit)"]
```

### Die 4 technischen Säulen

#### A) Dynamische Agenten-Definition (`define_subagent` & `invoke_subagent`)
- Standardmäßig steht bereits der eingebaute `research`-Subagent (Read-Only) bereit.
- Über `define_subagent` kann der Lead-Agent zur Laufzeit spezialisierte Rollen mit eigenem System-Prompt und gezielten Rechten (`EnableWriteTools=False` für Prüfer, `EnableWriteTools=True` für Umsetzer) registrieren und beliebig oft via `invoke_subagent` starten.

#### B) Workspace-Isolation (`Workspace`)
- **`inherit`:** Der Subagent teilt sich das Arbeitsverzeichnis mit dem Lead-Agenten (ideal für Read-Only-Agenten wie `researcher` oder `security-specialist`).
- **`branch` (Sandboxing):** Antigravity erzeugt einen isolierten Klon/Branch des Workspaces. Der `coder`-Agent kann gefahrlos Änderungen umsetzen und testen, ohne den Hauptstand zu gefährden.
- **`share`:** Geteiltes Basis-Repository (wie Git-Worktree) für speicherschonendes paralleles Arbeiten auf eigenen Branches.

#### C) Modell-Kaskadierung (`Model`) & Token-Sparsamkeit
- **`flash_lite`:** Sehr leicht und sparsam – für rein mechanische Prüf- und Hygiene-Skills (`gitignore-analyzer`, Log-/Status-Filterung).
- **`flash`:** Schnell und kostengünstig – Standard für **`researcher`** (Code-Suche), **`tester`** (`unit-testing`, `test-ui`, `test-e2e` – Tests ausführen und Resultat zurückmelden braucht kein High-End-Modell) sowie Routine-Skills (`code-quality-linting`, `tech-docs`, `user-docs`, `api-documentation`).
- **`pro` / `inherit`:** Volle Denk- und Architekturkapazität – für **`coder`** (Implementierung, `code-refactoring`) und **zwingend für den `security-specialist` (`security-audit`)**, der ausdrücklich von der Herabstufung ausgenommen ist.

#### D) Reaktives Messaging (Kein Polling!)
Subagenten laufen asynchron im Hintergrund. Der Lead-Agent wartet nicht aktiv in einer Schleife, sondern wird vom Event-System automatisch aufgeweckt, sobald ein Subagent fertig ist oder via `send_message` eine Rückfrage stellt.

---

## 4. Antigravity-Entwurfsmuster in der Praxis

### Muster 1: Research Offloading (Kontext-Schonung)
Wenn 30+ Dateien durchsucht werden müssen, erledigt der Read-Only-`researcher` die Suche in einem separaten Kontext und liefert dem Lead-Agenten nur eine präzise Zusammenfassung inkl. betroffener Dateipfade und Schnittstellen.

### Muster 2: Branching Sandbox (`Workspace="branch"`)
Für Features (`feat/<kurzname>`) und Bugfixes (`bug/<kurzname>`) arbeitet der `coder` strukturiert eine Aufgabe nach der anderen im eigenen Branch ab (ausgehend von `dev`, sofern vorhanden). Neue Branches werden nur bei einer neuen Aufgabe vom Nutzer erstellt. Schlagen Tests fehl, bleibt der Hauptzweig sauber; sind alle Prüfungen grün, **fragt der Agent aktiv nach**, ob auf **`dev` (Sammel-Branch)** oder **`main`/`master`** gemergt werden soll – nach Absegnung führt er den Merge durch und löscht den erledigten `feat/`-/`bug/`-Branch (`git branch -d`).

### Muster 3: Dynamic Specialist Factory (`define_subagent`)
Für wiederkehrende Prüfaufgaben (z. B. SQL-Injection-Auditor, API-Vertragsprüfer oder Accessibility-Tester) werden ad-hoc Read-Only-Spezialisten mit eng fokussiertem Prompt erzeugt.

### Muster 4: Token-optimierte Pipeline mit automatischem Unit-Test & manuellen Gates
Unser verbindliches Produktionsmuster aus [`templates/AGENTS.md.template`](../templates/AGENTS.md.template) kombiniert maximale Token-Sparsamkeit im Entwicklungsalltag mit vollständiger Sicherheitsabdeckung vor Releases:

```mermaid
flowchart TD
    User(["Nutzer / Anforderung"])
    Journal[("docs/JOURNAL.md<br/>(Session-Kontext)")]
    Res["1. researcher<br/>(Read-Only | Code-Analyse & Handover-Spec | Model='flash')"]
    Coder["2. coder<br/>(Eigener Branch | Implementierung nach AGENTS.md | Model='pro'/'inherit')"]
    Tester["3. tester<br/>(Automatischer Unit-Test | Skill: unit-testing | Model='flash')"]
    Done(["Feature bereit im Branch (feat/ oder bug/)<br/>Unit-Test GRÜN & docs/JOURNAL.md aktualisiert<br/>-> Nutzer wegen Merge auf dev / main fragen!"])
    OptE2E["Manuell getriggerte E2E- / UI-Tests<br/>(Skills: test-e2e, test-ui | Model='flash')"]
    OptSec["Manuell getriggertes Security-Audit<br/>(security-specialist | Model='pro'/'inherit')"]

    Journal -.->|"Zuerst lesen"| Res
    User --> Res
    Res -->|"Handover-Spec"| Coder
    Coder <-.->|"Fachliche Frage / neues Paket"| User
    Coder <-->|"Technische Plan-Abweichung"| Res
    Coder -->|"Feature fertiggestellt"| Tester
    Tester -->|"Test fehlgeschlagen"| Coder
    Tester -->|"Unit-Tests GRÜN (Exit-Code 0)"| Done

    User -.->|"Manueller Trigger vor Release:<br/>E2E- / UI-Tests anfordern"| OptE2E
    User -.->|"Manueller Trigger vor Release:<br/>Security-Audit anfordern"| OptSec
    OptE2E -->|"Ergebnis"| Done
    OptSec -->|"Audit PASSED"| Done
```

### Verbindliche Eskalations- und Sicherheitsregeln im Ablauf
1. **Prinzip der minimalen Rechte (Least Privilege):** `researcher` und `security-specialist` laufen strikt ohne Schreibrechte (`EnableWriteTools=False`).
2. **Klare Eskalationswege für den `coder`:**
   - **Fachliche Unklarheit oder benötigte externe Bibliothek** ➔ Direkte Rückfrage beim **Nutzer**.
   - **Technische Abweichung vom Architektur-Plan** ➔ Kein eigenmächtiges Abweichen, sondern Rückfrage nach einer Alternative beim **`researcher`** via `send_message`.
3. **Automatischer Unit-Test & Manuelle Trigger (Token-Sparsamkeit):** Nach Fertigstellung eines Features wird standardmäßig **nur der Unit-Test** durch den `tester` (`Model="flash"`) ausgeführt. **End-to-End-Tests** (`test-e2e` / `test-ui`) und das **Security-Audit** (`security-specialist`, `Model="pro"` / `"inherit"`) werden **nur noch manuell auf Nutzerwunsch getriggert**. Werden Tests und Audit vom Nutzer parallel beauftragt, greift der **Fail-Fast Kill-Switch** (`manage_subagents(Action="kill")`), falls Tests fehlschlagen.
4. **Kontrollierte Branch-Steuerung, `dev`-Sammel-Branch & Merge-Freigabe:** Der `coder` arbeitet sequenziell Aufgabe nach Aufgabe in `feat/<kurzname>`- bzw. `bug/<kurzname>`-Branches (neue Branches nur bei neuer Aufgabe) und committet auf Deutsch (`feat:`, `bugfix:`, `refactor:`, `test:`, `docs:`, `chore:`). Nach Fertigstellung fragt der Agent aktiv beim Nutzer nach – nach ausdrücklicher Absegnung führt der Agent den Merge auf **`dev` (Sammel-Branch)** oder **`main`/`master`** durch und räumt den erledigten `feat/`-/`bug/`-Branch per `git branch -d` auf (`dev` bleibt bestehen).
5. **Abschluss in `docs/JOURNAL.md`:** Nach erfolgreichem QA- und Security-Gate werden die Ergebnisse (inkl. Verweis auf `docs/unit_test_report.md` und `docs/security_audit_report.md`) chronologisch oben im Projekt-Journal festgehalten.

---

## 5. Überwachung & Best Practices im Alltag

- **Fortschritt beobachten:** Im Antigravity Desktop-UI (Auxiliary Pane ➔ *Subagents* & *Transcripts*) lassen sich laufende Hintergrund-Agenten und ihre isolierten Denkprozesse jederzeit live einsehen.
- **Kleine, klar abgegrenzte Aufträge:** Je schärfer die Handover-Spec des `researcher` (betroffene Module, Signaturen, Randfälle, gewünschte Tests), desto sauberer und schneller liefert der `coder`.
- **Immer zuerst `docs/JOURNAL.md` pflegen:** So starten neue Sessions sofort mit vollständigem Kontext, ohne alte Chats nachlesen zu müssen.
