# Projekt-Journal (`agent-suite`)

> **Zweck dieser Datei:**
> Chronologisches Entwicklungs-, Architektur- und Entscheidungsprotokoll für `agent-suite`.
> Neue Einträge werden verbindlich **ganz oben** (neueste zuerst) eingefügt und zu Beginn jeder Sitzung zuerst gelesen.

---

## [2026-11-28 19:57] – Initialisierung des `agent-suite` Monorepos, Agent Harness & Skill-Sets
- **Durchgeführte Änderungen:**
  - Modulare Monorepo-Verzeichnisstruktur angelegt: `core/` (C# / .NET 10 Solution), `wiki/` (Python / Django-Wiki-Modul), `docs/` (Projektdokumentation & Journal) und `.agents/skills/` (Projekt-Skills).
  - Alle 15 produktiven Skills inklusive Prüfskripten (`check_harness.py`, `check_downloads.py`) aus dem Referenz-Baukasten `../ai_dev_sample/templates/.agents/skills/` vollständig nach `.agents/skills/` übernommen (`api-documentation`, `code-quality-linting`, `code-refactoring`, `dependency-cve-audit`, `gitignore-analyzer`, `harness-audit`, `performance-profiling`, `prompt-security-audit`, `security-audit`, `tech-docs`, `test-e2e`, `test-ui`, `ui-preview`, `unit-testing`, `user-docs`).
  - `AGENTS.md` im Root-Verzeichnis (`agent-suite/AGENTS.md`) gemäß den verbindlichen Projektspezifikationen (4-Phasen-Fahrplan, C#/.NET 10 + Python/Django-Whitelist, `sBuffy`/`iBuffy`-Konventionen, direkte produktionsreife Arbeitsweise ohne Didactic Mentor Mode) erstellt.
  - `.gitignore` für C#/.NET (`bin/`, `obj/`, `*.user`, `*.suo`), Python/Django, Secrets (`.env`, `*.pem`, `*.key`) und lokale SQLite-Datenbanken (`*.db`, `*.sqlite3`) erweitert.
- **Architekturentscheidungen (Warum):**
  - Strikte Entkopplung zwischen dem C#/.NET 10 Core-Backend (`core/` mit EF Core Mock-ERP, MCP-Server/-Clients, Semantic Kernel Orchestrator und Runtime-Cybersecurity-Harness) und dem autarken Django-Wiki (`wiki/`).
  - Produktiver, direkter Entwicklungsmodus ohne didaktischen Lernmodus, abgesichert durch die globale `~/.gemini/GEMINI.md` und die projektspezifische `AGENTS.md`.
- **Verifikation:** `check_downloads.py & Verzeichnis-/Skill-Prüfung PASSED`
- **Offene Punkte / Nächste Schritte:**
  - Start von **Phase 1**: Aufbau des komplexen 16-Tabellen-Mock-ERPs in `core/` (C# / .NET 10, Entity Framework Core, Code-First, GoBD-Belegkette & Seeder).
