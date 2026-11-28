---
name: api-documentation
description: Erstellt und aktualisiert OpenAPI-Spezifikationen, Endpunkt-Dokumentationen und Swagger-Schemas.
---

# SKILL: API-Dokumentation & Schema-Pflege

> **Zweck:**
> Dieser Skill standardisiert die Dokumentation von REST-Schnittstellen und stellt sicher, dass Code und API-Spezifikation synchron bleiben.

## 1. Endpunkt-Analyse
- Prüfe alle neuen oder geänderten Router und Service-Methoden.
- Stelle sicher, dass HTTP-Statuscodes (z. B. 200, 201, 400, 404) und Antwortmodelle dokumentiert sind.

## 2. Typisierung & Validierungsmodelle
- Verifiziere, dass Eingabeparameter über Pydantic- oder Schema-Klassen typsicher modelliert sind.
- Ergänze Beschreibungen (`description`) zu jedem Schema-Feld.

## 3. Generierung & Export
- Generiere das OpenAPI-Schema (z. B. `docs/openapi.json`):
  `python3 -m scripts.export_openapi`
- Prüfe, ob die erzeugte JSON-/YAML-Datei gültig ist und keine Syntaxfehler enthält.
