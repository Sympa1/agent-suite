---
name: performance-profiling
description: Strukturierte Performance-, Latenz- und Speicheranalyse nach dem Prinzip "Messen statt Raten" (Baseline, Bottleneck-Isolierung, gezielte Optimierung, Vorher/Nachher-Beleg) mit Bericht in docs/performance_report.md.
---

# SKILL: Performance-Analyse, Profiling & Optimierung (`performance-profiling`)

> **Rolle & Einsatzzweck:**
> Dieser Skill leitet den **`researcher`-**, **`coder`-** und **`tester`-Agenten** bei Laufzeit-, Speicher- oder UI-Frame-Engpässen an.
> **Goldene Regel:** Es wird **niemals blind optimiert** – jede Optimierung basiert auf reproduzierbaren Messwerten (Baseline) und muss durch eine Vorher/Nachher-Messung sowie 100 % grüne Tests belegt werden.

---

## 1. Harte Leitplanken (Core Harness)

1. **Messen vor Optimieren:** Ohne reproduzierbare Baseline-Messung (Zeit, Speicher, Frame-Drops oder Allokationen) darf kein Produktionscode „auf Verdacht“ umgebaut werden.
2. **Kein Verhaltensbruch & kein Test-Skip:** Alle bestehenden Unit-, UI- und E2E-Tests (`{{TEST_COMMAND}}`) müssen vor und nach der Optimierung mit Exit-Code 0 bestehen.
3. **Lesbarkeit & Konventionen bewahren:** Optimierungen dürfen Clean Code, SRP, englische Bezeichner, `sBuffy`/`iBuffy`-Pufferkonventionen und deutsche *Warum*-Kommentare nicht opfern. Jeder nicht-triviale Performance-Trick braucht einen klaren deutschen Kommentar zum *Warum*.
4. **Whitelist einhalten:** Keine externen Profiling- oder Performance-Bibliotheken ohne Nutzer-Freigabe in das Projekt installieren; nutze bevorzugt eingebaute SDK-/Standard-Werkzeuge.

---

## 2. 4-Phasen-Profiling-Workflow

### Phase 1: Reproduzierbare Baseline erfassen
Definiere einen deterministischen Benchmark-Fall (feste Eingabedaten, feste Wiederholungszahl `iBuffyRuns`, Warmup-Lauf verwerfen) und messe den Ist-Zustand:

```bash
# A) Python (Standardbibliothek – keine Zusatzpakete nötig):
python3 -m cProfile -s cumtime -m pytest tests/ -k "benchmark"
python3 -c "import timeit; print(timeit.timeit('...', number=100))"

# B) Flutter / Dart (SDK-Bordmittel):
flutter test --reporter expanded
dart run --observe test/performance_test.dart
# Für UI-Frame-Analyse auf Zielgerät (Profile-Modus, nie Debug-Modus messen!):
# flutter run --profile
```

### Phase 2: Bottleneck isolieren (Hotspots statt Mikro-Optimierung)
Prüfe gezielt die häufigsten Ursachen für Leistungsprobleme:
- **Algorithmik & Komplexität:** Verschachtelte Schleifen (`O(n^2)` statt `O(n)` / Hash-Lookup), wiederholte lineare Suchen oder unnötige Sortierungen in Hot-Paths.
- **Speicher & Allokationen:** Häufige Kopien großer Arrays/Byte-Puffer, String-Konkatenation in Schleifen statt Puffer (`StringBuffer` / `list.append` + `join`), fehlendes Freigeben großer Bilder/Streams.
- **I/O & Haupt-Thread-Blockaden:** Synchrone Datei-/DB-Zugriffe oder schwere Rechenarbeit auf dem UI-Thread statt im Background-Isolate / Worker-Thread.
- **UI-Rendering:** Unnötige Full-Tree-Rebuilds, fehlende `const`-Widgets/Memoization, zu große Bildauflösungen im Speicher ohne Caching/Downsampling.

### Phase 3: Gezielt optimieren (1 Hypothese pro Änderung)
- Implementiere immer nur **eine** klar abgegrenzte Optimierung pro Schritt, damit der Messeffekt eindeutig zuordenbar bleibt.
- Weicht die Optimierung von der geplanten Architektur ab, stimmt sich der `coder` vorab via `send_message` mit dem `researcher` ab.

### Phase 4: Vorher/Nachher-Verifikation & Regression-Schutz
- Führe exakt denselben Benchmark erneut aus (identische Daten, Umgebung und Wiederholungen).
- Führe `{{LINT_COMMAND}}` und `{{TEST_COMMAND}}` vollständig aus.
- Starte anschließend regulär die parallele Verifikation (`tester` + `security-specialist`).

---

## 3. Verbindlicher Performance-Bericht (`docs/performance_report.md`)

Erstelle oder aktualisiere nach jeder Performance-Optimierung die Datei `docs/performance_report.md`.

> **Wichtig (Datenschutz & Public-Repo-Konformität):** In den Berichten dürfen **keine persönlichen Systempfade** (`/home/<username>/...` oder `C:\Users\<username>\...`) aufgeführt werden. Verwende ausschließlich sprechende Komponenten- und Methodennamen!

```markdown
# Performance- & Profiling-Bericht: {{PROJECT_NAME}}

- **Datum & Uhrzeit:** [YYYY-MM-DD HH:MM:SS]
- **Ziel-Komponente:** [z. B. DocumentDetector / LifeCurvePainter / CoreEngine]
- **Messumgebung & Modus:** [z. B. Release/Profile-Modus, Eingabegröße, Anzahl Durchläufe]
- **Gesamtergebnis:** `[VERBESSERT (PASSED) | KEIN SIGNIFIKANTER GEWINN | VERWORFEN]`

---

## 1. Vorher / Nachher Messergebnisse
| Metrik / Szenario | Baseline (Vorher) | Optimiert (Nachher) | Veränderung |
| :--- | :--- | :--- | :--- |
| Laufzeit (Median / P95) | `[z. B. 420 ms]` | `[z. B. 95 ms]` | `[z. B. -77 % / 4,4x schneller]` |
| Spitzen-Speicher (Peak RAM) | `[z. B. 148 MB]` | `[z. B. 52 MB]` | `[z. B. -65 %]` |
| UI-Frame-Zeit / FPS (falls UI) | `[z. B. 24 ms / Drops]` | `[z. B. 6 ms / 60 FPS]` | `[OK]` |

## 2. Identifizierter Bottleneck & Ursache
- **Hotspot:** `[Komponente & Methode]`
- **Ursache:** `[Präzise technische Erklärung des Engpasses]`

## 3. Umgesetzte Optimierung (Warum)
- `[Beschreibung der konkreten Änderung und Begründung, warum sie sicher & wartbar ist]`

## 4. Verifikation
- **Unit-/UI-Tests (`{{TEST_COMMAND}}`):** `[PASSED – 0 Regressionen]`
- **Linting (`{{LINT_COMMAND}}`):** `[PASSED]`
- **Whitelist & Security:** `[Keine neuen externen Abhängigkeiten eingeführt]`
```
