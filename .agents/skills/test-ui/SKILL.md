---
name: test-ui
description: Führt automatisierte Headless-GUI-, State-Machine- und Interaktionstests sowie eine kritische UX-Prüfung aus Endnutzersicht (ux-reviewer) durch, beachtet die Fail-Fast-Regel und dokumentiert technische UI-Tests sowie UX-Befunde in docs/ui_test_report.md.
---

# SKILL: Automatisierte UI-, State-Machine- & Kritische UX-Tests (`test-ui`)

> **Rolle & Einsatzzweck:**
> Dieser Skill wird vom **`ux-reviewer`-Agenten (Kritischer User)** (bzw. bei rein technischen Läufen vom `tester`) genutzt, um zwei Ebenen abzusichern:
> 1. **Technische UI- & State-Machine-Verifikation:** Grafische Benutzeroberflächen (z. B. Flutter-Widgets, PySide6/Qt-Widgets, Web-UI), Signal-Slot-Verbindungen und Zustandsautomaten headless und reproduzierbar testen.
> 2. **Kritische User-Experience-Prüfung (Critical User Persona):** Die Anwendung aus Sicht eines **ungeduldigen, kritischen Endnutzers** auf Bedienbarkeit, verständliche Fehlermeldungen, visuelles Feedback, Edge-Cases (z. B. Doppelklicks, leere Eingaben, Abbruch mitten im Flow) und Layout-Qualität (optional in Kombination mit echten Screenshots aus `ui-preview`) prüfen.

---

## 1. Headless GUI-Testsuite, Automatischer Screenshot-Render (`ui-preview`) & Fail-Fast

1. **Technische Headless-GUI-Tests starten:**
   ```bash
   QT_QPA_PLATFORM=offscreen pytest tests/test_ui.py -v --tb=short
   # bzw. bei Flutter: flutter test test/ui/
   ```
2. **Automatische Screenshot-Generierung & Visuelle Inspektion (Kopplung mit [`ui-preview`](../ui-preview/SKILL.md)):**
   - **Pflicht-Check vor der UX-Bewertung:** Prüfe, ob unter `docs/img/*.png` aktuelle Screenshots des gerade gebauten/geänderten UI-Stands existieren.
   - **Fehlen aktuelle Screenshots (oder wurde das UI geändert):** Rufe **automatisch den Workflow aus [`.agents/skills/ui-preview/SKILL.md`](../ui-preview/SKILL.md)** auf, um echte High-Res-Screenshots der Anwendung headless nach `docs/img/` zu rendern (und `docs/UI_PREVIEW.md` sowie das Carousel-Artifact zu aktualisieren).
   - **Multimodale Bildprüfung (`read_file` auf die PNGs):** Lies die gerenderten PNG-Dateien (`docs/img/*.png`) anschließend direkt mit `read_file` ein, um das echte visuelle Bild (Layout, Kontraste, abgeschnittene Texte, Abstände) mit eigenen Augen als kritischer User zu begutachten – verlasse dich niemals nur auf den Quellcode!
3. **Fail-Fast-Kopplung im 5-Agenten-Workflow:**
   Schlägt ein UI- oder State-Machine-Test fehl, bricht der `ux-reviewer` (bzw. `tester`) das ggf. parallel laufende Security-Audit des `security-specialist`-Agenten **sofort ab (`manage_subagents(Action="kill")`)** und meldet den Fehler direkt an den `coder`-Agenten zurück!

---

## 2. Prüfschwerpunkte: Technische UI & Kritische User Experience (UX)

### 2.1 Technische UI-Komponenten & State-Machine
- **Fensterattribute & Initialzustand:** Korrekte Flags (z. B. Frameless, Always-On-Top, Transparenz) und definierter Startzustand (`IDLE`).
- **Zustandsübergänge (State Machine):** Deterministische Übergänge über alle UI-Zustände (z. B. `IDLE -> RECORDING/ACTIVE -> PROCESSING -> READY -> EXPANDED -> IDLE`).
- **Signal-Slot- & Thread-Entkopplung:** Langlaufende Operationen blockieren niemals den UI-Event-Loop; Kommunikation erfolgt sauber über Signale/Events.
- **Interaktion & Zwischenablage:** Korrekte Übernahme von Benutzereingaben, Editor-Änderungen und Kopieraktionen.

### 2.2 Kritische UX-Prüfung (Persona: „Kritischer Endnutzer“)
Prüfe jeden Screen und User-Flow streng aus Sicht eines echten Anwenders:
- **Selbsterklärende Bedienung & Orientierung:** Ist sofort erkennbar, was der aktuelle Screen tut und was der nächste logische Schritt (Primary Action) ist?
- **Feedback & Ladezustände:** Gibt es bei jeder Aktion sofortiges visuelles Feedback (Loading-Spinner, Fortschrittsbalken, deaktivierte Buttons gegen versehentliche Doppelklicks)?
- **Verständliche Fehlermeldungen statt kryptischer Fehler:** Werden Fehleingaben, fehlende Berechtigungen oder Netzwerk-/Dateifehler mit klaren, hilfreichen deutschen Hinweisen abgefangen (kein stiller Absturz, kein roher Stacktrace)?
- **Ungewöhnliches Nutzerverhalten (Chaos / Edge-Cases):** Was passiert bei leeren Eingaben, extrem langen Texten, schnellem Mehrfachklicken, Fenstergrößenänderung oder Abbruch (`ESC` / Zurück-Button)?
- **Visuelle Konsistenz (optional mit `ui-preview`):** Sind Texte lesbar, Kontraste ausreichend und keine Elemente abgeschnitten oder überlappend?

---

## 3. Verbindlicher UI- & UX-Testbericht (`docs/ui_test_report.md`)

Erstelle oder aktualisiere nach jedem Durchlauf zwingend die Datei `docs/ui_test_report.md`.

> **Wichtig (Datenschutz & Public-Repo-Konformität):** In den Berichten dürfen **keine persönlichen Dateipfade** (`/home/<username>/...` oder `C:\Users\<username>\...`) aufgeführt werden. Verwende ausschließlich Komponenten- und Testnamen!

```markdown
# UI-, State-Machine- & UX-Testbericht: {{PROJECT_NAME}}

- **Datum & Uhrzeit:** [YYYY-MM-DD HH:MM:SS]
- **Prüfer:** `ux-reviewer` (Skill: `test-ui`)
- **Plattform & Modus:** [Linux / Windows / Mobile – Headless]
- **Geprüfte UI-Komponenten:** [z. B. MainWindow / PillWindow, StatusWidget]
- **Gesamtergebnis:** `[PASSED / FAILED / UX-OPTIMIERUNG EMPFOHLEN]`

## 1. Ausgeführte technische UI-Test-Suiten
| Testfall | Status | Geprüftes Verhalten |
| :--- | :--- | :--- |
| `test_ui_initial_flags_and_state` | `PASSED / FAILED` | Fensterattribute & Initialzustand (`IDLE`) |
| `test_ui_state_machine_transitions` | `PASSED / FAILED` | Vollständiger Zustandszyklus der UI |
| `test_ui_user_interaction_and_copy` | `PASSED / FAILED` | Benutzerinteraktion, Editor & Clipboard-Übergabe |

## 2. Kritische UX-Evaluation (Sicht des kritischen Endnutzers)
| UX-Kriterium | Bewertung (`OK` / `WARNUNG` / `MANGEL`) | Beobachtung & konkrete Verbesserungsempfehlung |
| :--- | :--- | :--- |
| **Bedienfluss & Klarheit (Intuitivität)** | `[OK / WARNUNG]` | `[z. B. Hauptaktion sofort klar erkennbar]` |
| **Visuelles Feedback & Ladezustände** | `[OK / WARNUNG]` | `[z. B. Button sperrt bei Klick sauber gegen Doppelklick]` |
| **Fehlermeldungen & Edge-Cases** | `[OK / MANGEL]` | `[z. B. Klare deutsche Meldung bei ungültiger Eingabe]` |
| **Layout, Lesbarkeit & Ergonomie** | `[OK / WARNUNG]` | `[z. B. Keine abgeschnittenen Texte oder Overflows]` |

## 3. Zusammenfassung & Handlungsbedarf
- **Technische Zustandsmaschine:** `[Alle Zustandsübergänge und Signal-Slot-Verbindungen arbeiten fehlerfrei.]`
- **UX-Fazit des kritischen Users:** `[Kurzes Urteil + ggf. konkrete To-dos für den coder-Agenten]`
```
