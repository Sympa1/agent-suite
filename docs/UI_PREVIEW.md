# `agent-suite` – UI-Vorschau & Screen-Übersicht

> **Stand:** 2026-11-29 | **Theme / Modus:** Dark Mode (Zero-CDN, gerendert mit Headless Chromium 158 @2x Retina)  
> Die entkoppelte Web-Konsole (`frontend/`) basiert auf einer klaren, kontraststarken Dark-Palette (`#0f172a` / `#1e293b` / `#38bdf8`) ohne externe CDN-Abhängigkeiten und steuert Chat (SSE/A2A), n8n-Workflow-Graphen, Custom Tools, Human-in-the-Loop-Freigaben sowie den ERP-Adapter.

---

## 1. Multi-Agenten-Chat (SSE & `<untrusted_data>`-Isolierung)
![Multi-Agenten-Chat](img/01_chat_sse.png)

**Was man sieht:**
- Oben die Verbindungsleiste mit Orchestrator-URL, optionalem `Operator-Key`-Passwortfeld, `Verbinden`-Button und dem gelben Status-Badge (`Demo-Modus (Offline)`).
- Links die Persona-Auswahl (*Fibi Buchhaltung & GoBD*), das Nachrichtenfeld und Schnelltest-Chips (`KD-10002 Mahnstufe 3`, `KD-10005 Untrusted-Test`, `Wiki: GoBD Storno`).
- Rechts der Antwort-Stream inklusive sichtbar gekapselter CRM-Notiz (`<untrusted_data source="CustomerNote:KD-10005:5">`) zur Abwehr von Indirect Prompt Injections.

---

## 2. n8n-artiger Node-Graph Workflow-Builder („Szenario: Rote Schuhe Retoure“)
![n8n Node-Graph Workflow-Builder](img/02_n8n_workflow_shoes.png)

**Was man sieht:**
- Oben die Node-Palette (`+ Trigger`, `+ SQL-Abfrage`, `+ KI-Prüfung`, `+ ERP/Wiki Aktion`, `+ IF-Bedingung`, `+ Freigabe-Gate`, `+ Ergebnis`) sowie den Preset-Button **Szenario: Rote Schuhe Retoure**.
- Auf dem Raster-Canvas alle 7 Nodes (`N1` Trigger $\rightarrow$ `N2` SQL Kunde $\rightarrow$ `N3` SQL Artikel Rot $\rightarrow$ `N4` KI Retourenfrist $\rightarrow$ `N5` IF Retoure erlaubt? $\rightarrow$ `N6` Dummy-Retourenlabel / `N7` Ergebnis), farblich verbundene SVG-Bézier-Kanten (`true` grün, `false` rot) und grüne Ausführungsrahmen.
- Rechts der **Node-Inspektor** mit Read-Only-`SELECT`-SQL-Editor und Parameter-Mapping (`"{{n1.customer}}"`).

---

## 3. Deklarativer Custom-Tool-Builder
![Custom-Tool-Builder](img/03_custom_tools.png)

**Was man sieht:**
- Links das Formular zur deklarativen Anlage neuer Werkzeuge (`ErpReadQuery`, `WorkflowTrigger`, `ExternalMcp`) ohne `eval` oder dynamischen Code, inklusive Human-in-the-Loop-Checkbox.
- Rechts die Liste der bereits registrierten Custom Tools (`Erp.ReadBlockedCustomers`).

---

## 4. Freigaben & Security-Harness (Human-in-the-Loop & Red-Teaming)
![Freigaben und Security-Harness](img/04_security_approvals.png)

**Was man sieht:**
- Links die offene Human-in-the-Loop-Freigabeanfrage (`[Pending] Erp.CreateCancellationInvoice`) mit den Buttons **Freigeben** und **Ablehnen**.
- Rechts die ausgeführte **Red-Teaming-Suite** (`RT-01` CRM-Prompt-Injection, `RT-02` Wiki-Prompt-Injection, `RT-03` SSRF-Protection – alle `Passed: true`) sowie der Bereich für das Security-Audit-Log.

---

## 5. ERP-Adapter & 3-Datenbanken-Status
![ERP-Adapter und 3-DB-Status](img/05_erp_adapter.png)

**Was man sieht:**
- Links die Profil-Anlage für `MockSqlite`, `AeinsPostgreSql`, `PostgreSql` und `MsSql` (Zugangsdaten werden über `IDataProtector` geschützt).
- Rechts die Übersicht unserer strikt entkoppelten 3-Datenbanken-Architektur (`mock_erp.db`, `wiki.db`, `orchestrator.db`).
