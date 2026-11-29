# Benutzerhandbuch: `agent-suite` Konsole

> **Willkommen bei `agent-suite`!**  
> Diese Oberfläche hilft Ihnen, Geschäftsprozesse rund um Kunden, Aufträge, Mahnstufen und Prozess-Anleitungen mithilfe spezialisierter KI-Assistenten (*Fibi* für Buchhaltung, *Klaus Werner* als Allrounder) sicher zu prüfen und wiederkehrende Abläufe als Bausteine zu automatisieren.

---

## 1. Schnellstart in 3 Schritten

```mermaid
flowchart LR
    Start(["1. Testdatenbanken bereitstellen<br/>(Python-Skripte ausführen)"]) --> OpenUI["2. Web-Konsole öffnen<br/>(frontend/index.html im Browser)"]
    OpenUI --> Action{"3. Modus wählen"}
    Action -- "Backend läuft" --> Live["Klick auf 'Verbinden'<br/>(Grünes Badge: Verbunden)"]
    Action -- "Ohne Backend" --> Demo["Sofort im Demo-Modus<br/>alle Funktionen testen"]
```

1. **Testdatenbanken prüfen (optional, bereits enthalten):**
   - Mock-ERP-Testdatenbank (`core/data/mock_erp.db`), Wiki-Testdatenbank (`wiki/data/wiki.db`) und Orchestrator-Datenbank (`core/data/orchestrator.db`) liegen bereits startbereit vor.
2. **Web-Konsole starten:**
   ```bash
   python3 -m http.server 5500 --directory frontend
   ```
   Öffnen Sie anschließend `http://127.0.0.1:5500` im Browser.
3. **Verbinden oder direkt testen:**
   - Läuft das C#-Backend (`dotnet run --project core/src/AgentSuite.McpServer`), klicken Sie oben rechts auf **Verbinden**.
   - Ohne laufendes Backend bleibt die Oberfläche automatisch im **Demo-Modus (Offline)** und beantwortet alle Schnelltests lokal.

---

## 2. Arbeitsabläufe & Hauptfunktionen

### A) Multi-Agenten-Chat (SSE & A2A)
1. Wählen Sie links unter **Aktive Persona** entweder **Fibi (Buchhaltung & GoBD)** oder **Klaus Werner (Allrounder)**.
2. Nutzen Sie einen der **Schnelltest-Buttons** (z. B. *KD-10002 Mahnstufe 3* oder *KD-10005 Untrusted-Test*) oder geben Sie Ihre eigene Frage ein.
3. Klicken Sie auf **Per SSE senden** (laufende Textausgabe) oder **Als A2A-Task (`/a2a`)**.

### B) n8n-artiger Node-Graph Workflow-Builder (inkl. SQL-Abfragen & KI-Prüfung)
- Im Tab **Visueller Workflow-Builder** gestalten Sie Abläufe frei auf einem Raster-Canvas:
  1. **Nodes hinzufügen:** Über `+ Trigger`, `+ SQL-Abfrage` (sichere Read-Only `SELECT`-Abfrage pro Node mit `@param` und `{{nodeId.feld}}`), `+ KI-Prüfung` (bewertet Vor-Node-Daten gegen das Wiki), `+ ERP/Wiki Aktion` (inkl. `Shipping.CreateReturnLabel`), `+ IF-Bedingung` (`true`/`false`), `+ Freigabe-Gate` oder `+ Ergebnis`.
  2. **Fertige Szenarien testen:** Klicken Sie auf **Szenario: Rote Schuhe Retoure**, um den kompletten Fall (`Kunde finden` $\rightarrow$ `SQL: Rote Schuhe filtern` $\rightarrow$ `KI: Retourenfrist & Gratis-Versand` $\rightarrow$ `IF` $\rightarrow$ `Dummy-Retourenlabel`) sofort durchzuspielen.
  3. **Verschieben & Verbinden:** Nodes frei per Maus ziehen; zum Verknüpfen erst einen Ausgangs-Port (`out` / `true` / `false`) und anschließend den `in`-Port der Ziel-Node anklicken.
  4. **Inspektor & Ausführen:** Rechts SQL-Abfrage, KI-Auftrag, Parameter-JSON (`{{n2.CustomerId}}`) oder Bedingung bearbeiten und mit **Graph ausführen** deterministisch starten.

### C) Freigaben & Security-Harness (Schutz vor Fehlbuchungen)
```mermaid
stateDiagram-v2
    [*] --> WartetAufFreigabe: Kritische Schreibaktion angefordert
    WartetAufFreigabe --> Freigegeben: Klick auf "Freigeben"
    WartetAufFreigabe --> Abgelehnt: Vorgang verworfen
    Freigegeben --> Protokolliert: Eintrag im Audit-Log
    Abgelehnt --> Protokolliert: Aktion sicher gestoppt
```

- Verdächtige Anweisungen aus externen E-Mails oder Wiki-Artikeln (wie bei Testkunde `KD-10005`) werden automatisch in `<untrusted_data>`-Blöcken eingesperrt und **niemals** als Befehl ausgeführt.
- Kritische Buchhaltungsaktionen (z. B. Stornorechnung oder Liefersperre aufheben) warten im Tab **Freigaben & Security-Harness**, bis ein Mensch ausdrücklich **Freigeben** klickt.

---

## 3. Bedienelemente & Statusanzeigen

| Bereich / Anzeige | Bedeutung |
| :--- | :--- |
| **Verbunden (C# Orchestrator)** *(grün)* | Live-Verbindung zum C#-Backend aktiv. |
| **Demo-Modus (Offline)** *(gelb)* | Lokaler Testbetrieb ohne laufenden Server aktiv. |
| **Wird verarbeitet...** *(Button gesperrt)* | Anfrage läuft; schützt vor versehentlichen Doppelklicks. |
| **Custom-Tool-Builder** | Legt neue lesende Abfrage-Werkzeuge ohne Programmierung an. |
| **ERP-Adapter** | Speichert Zugangsdaten zu *aeins*, PostgreSQL oder MSSQL verschlüsselt (`Password=***`). |

---

## 4. Fehlerbehebung (Troubleshooting)

```mermaid
flowchart TD
    Problem(["Problem aufgetreten"]) --> Typ{"Was wird angezeigt?"}
    Typ -- "Status bleibt auf Demo-Modus" --> FixConn["Prüfen, ob C# McpServer unter Port 5000 läuft und URL stimmt"]
    Typ -- "Hinweis: Pflichtfelder ausfüllen" --> FixInput["Tool-Name/Beschreibung bzw. Nachricht nicht leer lassen"]
    Typ -- "Fehler: Ungültiges Parameter-JSON" --> FixJson["JSON-Syntax prüfen, z. B. doppelte Anführungszeichen verwenden"]
```
