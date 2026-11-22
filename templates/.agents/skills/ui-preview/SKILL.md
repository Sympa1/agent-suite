---
name: ui-preview
description: Erstellt echte High-Res-Screenshots der App/Anwendung, speichert sie dauerhaft unter docs/img/, dokumentiert jeden Screen verständlich in docs/UI_PREVIEW.md, bindet sie als Galerie in README.md ein und präsentiert zusätzlich eine interaktive Karussell-Vorschau als Antigravity-Artifact (ui_preview_walkthrough.md).
---

# SKILL: Interaktive App- & UI-Vorschau (`ui-preview`)

> **Rolle & Einsatzzweck:**
> Immer wenn der Nutzer nach einer **Vorschau der App / Anwendung**, einem **UI-Walkthrough** oder **Screenshots der aktuellen Oberfläche** fragt, erstellt dieser Skill echte, hochauflösende Screenshots der realen Anwendung:
> 1. **Dauerhaft im Repository (`docs/img/` + `docs/UI_PREVIEW.md` + `README.md`):** Screenshots ausschließlich unter **`docs/img/`** (keine doppelten `docs/screenshots/`-Ordner!), erklärende Detail-Doku in **`docs/UI_PREVIEW.md`** sowie eine kompakte **Screenshot-Galerie direkt in `README.md`** (mit relativen Bildpfaden, 100 % GitHub-/Public-Repo-tauglich).
> 2. **Interaktiv in Antigravity:** Zusätzlich ein **Carousel-Artifact (`ui_preview_walkthrough.md`)** mit Previous/Next-Navigation direkt im Vorschaufenster.
>
> **Modell-Hinweis (Token-Sparsamkeit):** Kann kostensparend auf `Model="flash"` ausgeführt werden.

---

## 1. Harte Leitplanken (Core Harness)

1. **Echte gerenderte App-Screens statt ASCII/Mockups:** Es werden ausschließlich echte, aus dem aktuellen Quellcode der Anwendung gerenderte Screenshots gezeigt – niemals handgezeichnete Platzhalter oder veraltete Bilder.
2. **Dauerhafte Ablage unter `docs/img/` + `docs/UI_PREVIEW.md`:**
   - Alle finalen PNG-Screenshots werden sprechend benannt unter **`docs/img/`** gespeichert (z. B. `docs/img/01_home.png`, `docs/img/02_editor.png`).
   - Die Datei **`docs/UI_PREVIEW.md`** referenziert alle Bilder ausschließlich über **relative Pfade** (`img/01_home.png`) – **niemals** über absolute Entwickler-Systempfade (`/home/<username>/...`).
3. **Temporäre Hilfsskripte aufräumen:** Nur temporäre Preview-Testdateien (z. B. `test/_tmp_ui_preview_test.dart`) werden nach dem Rendern gelöscht; `docs/img/*.png` und `docs/UI_PREVIEW.md` bleiben sauber im Repository.
4. **Artifact-Einbettungsregel (KRITISCH):** Für das interaktive Antigravity-Karussell (`ui_preview_walkthrough.md`) werden die PNGs aus `docs/img/` zusätzlich ins Artifact-Verzeichnis (`<appDataDir>/brain/<conversation-id>/preview/`) kopiert und dort per absolutem Pfad eingebunden, damit die Antigravity-Vorschau sie zuverlässig rendert.
5. **Whitelist einhalten:** Keine zusätzlichen Screenshot-/Browser-Pakete ungefragt installieren – nutze vorhandene Bordmittel des Projekts.

---

## 2. Ablauf in 5 Schritten

### Schritt 1: Wichtige Screens & Zustände auswählen
Identifiziere die zentralen Ansichten der Anwendung (typischerweise **4–8 Screens**), z. B.:
- Startseite / Dashboard / Hauptansicht
- Aktive Kernfunktion (z. B. Editor, Spielfeld, Scanner, Formular)
- Detailansicht, Dialoge / Modals oder Einstellungsmenü
- Aktuelles Theme (z. B. Dark Mode / Light Mode) mit repräsentativen, realistischen Demo-Daten (keine leeren Blank-Screens!).

### Schritt 2: High-Res Screenshots headless rendern & nach `docs/img/` speichern
Lege `docs/img/` an (`mkdir -p docs/img`) und wähle das passende Verfahren für den Tech-Stack:

#### A) Flutter / Dart (über temporären Golden-Test)
1. Lege temporär eine Testdatei an (z. B. `test/_tmp_ui_preview_test.dart`), die die echten Screens mit realistischem Viewport (`SurfaceSize`, z. B. `412x915` für Mobile oder `1280x800` für Desktop) und hoher Pixeldichte (`devicePixelRatio = 2.0` oder `3.0`) rendert und via `matchesGoldenFile('../docs/img/01_home.png')` direkt nach `docs/img/` speichert.
2. Führe aus:
   ```bash
   flutter test --update-goldens test/_tmp_ui_preview_test.dart
   ```
3. **Aufräumen:** Lösche die temporäre Testdatei `test/_tmp_ui_preview_test.dart` wieder (die erzeugten Bilder in `docs/img/` bleiben erhalten!).

#### B) Python Desktop (PySide6 / Qt – Offscreen)
1. Rendere die echten Widgets headless mit `QT_QPA_PLATFORM=offscreen` und `QT_SCALE_FACTOR=2` über `widget.grab().save("docs/img/01_home.png")`.
2. Entferne temporäre Hilfsskripte, falls sie nicht dauerhaft Teil des Projekts sind.

#### C) Web / Frontend (HTML / React / Vue)
1. Starte den lokalen Dev-Server bzw. statischen Build und erstelle High-Res-Screenshots mit vorhandenen Headless-Browser-Werkzeugen bei realistischem Viewport und `deviceScaleFactor: 2`.
2. Speichere die PNGs direkt unter `docs/img/` und stoppe den temporären Dev-Server wieder.

### Schritt 3: Erklärende Markdown-Datei `docs/UI_PREVIEW.md` erstellen/aktualisieren
Schreibe bzw. aktualisiere **`docs/UI_PREVIEW.md`** auf Deutsch mit relativen Bildverweisen auf `img/*.png` und einer verständlichen Erklärung, was auf jedem Screenshot zu sehen ist:

```markdown
# {{PROJECT_NAME}} – UI-Vorschau & Screen-Übersicht

> **Stand:** [YYYY-MM-DD] | **Theme / Modus:** [z. B. Dark Mode / Light Mode]  
> Kurze Zusammenfassung des visuellen Designs (Farbpalette, Layout-Prinzip, wichtigste UI-Highlights).

---

## 1. Startseite / Dashboard
![Startseite / Dashboard](img/01_home.png)

**Was man sieht:**
- Beschreibung der sichtbaren Bereiche, Navigations- und Aktionselemente (Buttons, Statusanzeigen, Karten/Listen).
- Besonderheiten bei Bedienung, Ergonomie oder visuellem Feedback.

---

## 2. Kernfunktion / Aktive Ansicht
![Kernfunktion](img/02_main.png)

**Was man sieht:**
- Erklärung der Hauptinteraktion, Steuerelemente und Zustandsanzeigen.

---

## 3. Detailansicht / Dialog
![Detailansicht](img/03_detail.png)

**Was man sieht:**
- Erklärung der Detailinformationen, Optionen und Aktionen.
```

### Schritt 3b: Screenshot-Galerie in `README.md` einbinden
Binde die wichtigsten Screenshots aus **`docs/img/`** zusätzlich als kompakte, GitHub-kompatible Galerie-Tabelle direkt in die **`README.md`** im Projekt-Root ein (inkl. Verweis auf `docs/UI_PREVIEW.md`):

```markdown
## UI-Vorschau (Screenshots)

| Startseite / Dashboard | Kernfunktion | Detailansicht |
| :---: | :---: | :---: |
| <img src="docs/img/01_home.png" width="240" alt="Startseite" /> | <img src="docs/img/02_main.png" width="240" alt="Kernfunktion" /> | <img src="docs/img/03_detail.png" width="240" alt="Detailansicht" /> |

Ausführliche Beschreibungen zu allen Screens findest du in [`docs/UI_PREVIEW.md`](docs/UI_PREVIEW.md).
```

> **Wichtig:** Immer ausschließlich auf `docs/img/` verweisen – niemals einen zweiten redundanten Ordner (z. B. `docs/screenshots/`) anlegen.

### Schritt 4: Interaktives Antigravity-Carousel-Artifact (`ui_preview_walkthrough.md`) erstellen
1. Kopiere alle PNGs aus `docs/img/` nach `<appDataDir>/brain/<conversation-id>/preview/`.
2. Schreibe `<appDataDir>/brain/<conversation-id>/ui_preview_walkthrough.md` mit `write_file` und **verbindlichen `ArtifactMetadata`**:
   - `UserFacing: true`
   - `RequestFeedback: false`
   - `Summary`: Kurze deutsche Zusammenfassung der gezeigten Screens und des Themes/Stands.

Verwende exakt dieses Layout (4 Backticks für ````carousel und `<!-- slide -->` als Trenner):

````markdown
# {{PROJECT_NAME}} – UI-Vorschau (<Theme / Stand>)

> [!TIP]
> Kurze, prägnante Zusammenfassung des visuellen Designs (Farbpalette mit Hex-Codes, Layout-Highlights und wichtigste Neuerungen).

````carousel
![Slide 1 – Startseite / Dashboard](/absoluter/pfad/zum/artifact_dir/preview/01_home.png)
<!-- slide -->
![Slide 2 – Kernfunktion / Aktive Ansicht](/absoluter/pfad/zum/artifact_dir/preview/02_main.png)
<!-- slide -->
![Slide 3 – Detailansicht / Dialog](/absoluter/pfad/zum/artifact_dir/preview/03_detail.png)
````

## Enthaltene Slides
1. **Slide 1 – Startseite / Dashboard:** Kurze Beschreibung, was zu sehen ist.
2. **Slide 2 – Kernfunktion / Aktive Ansicht:** Kurze Beschreibung, was zu sehen ist.
3. **Slide 3 – Detailansicht / Dialog:** Kurze Beschreibung, was zu sehen ist.
````

### Schritt 5: Knappe Chat-Antwort mit Links
- Verlinke das interaktive Artifact (`[UI-Vorschau Walkthrough](file:///...)`) **sowie** die dauerhafte Projektdoku (`[docs/UI_PREVIEW.md](file:///...)`).
- Fasse den aktuellen Test-/Build-Stand kurz zusammen (1–3 Sätze) und frage nach visuellem Feedback.

---

## 3. Abschluss-Checkliste
- `[ ]` Alle Screenshots wurden aus der echten Anwendung in hoher Auflösung gerendert (keine abgeschnittenen Texte, keine Render-Overflows).
- `[ ]` Alle Screenshots liegen dauerhaft und eindeutig unter **`docs/img/`** (kein redundanter `docs/screenshots/`-Ordner).
- `[ ]` **`docs/UI_PREVIEW.md`** verweist über relative Pfade (`img/...`) auf jeden Screenshot und erklärt verständlich, was man sieht (keine persönlichen Systempfade!).
- `[ ]` **`README.md`** bindet die Screenshots aus `docs/img/` als kompakte Galerie-Tabelle ein und verlinkt auf `docs/UI_PREVIEW.md`.
- `[ ]` Alle PNGs wurden zusätzlich ins Artifact-Verzeichnis kopiert und in **`ui_preview_walkthrough.md`** (`UserFacing=True`, ````carousel) eingebunden.
- `[ ]` Temporäre Preview-Testskripte wurden entfernt; nur die gewünschten Dateien (`docs/img/*.png` und `docs/UI_PREVIEW.md`) verbleiben im Repo.
