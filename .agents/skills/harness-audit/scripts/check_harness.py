#!/usr/bin/env python3
"""Statischer Konsistenz-, Hygiene- und Sicherheits-Auditor fuer das AI Agent Harness.

Warum dieses Skript existiert:
Prueft automatisiert (Stufe 1 & Vorab-Check fuer Stufe 2), ob AGENTS.md, GEMINI.md,
docs/JOURNAL.md und alle Skills unter .agents/skills/ vollstaendig, redundanzarm,
frei von persönlichen Entwicklerpfaden und frei von verdächtigen Prompt-Injection-Mustern sind.
Verwendet strikt die Python-Standardbibliothek und die sBuffy/iBuffy-Namenskonvention.
"""

from pathlib import Path
import re
import sys
from typing import List, Tuple


# Muster fuer persoenliche Entwickler-Systempfade, die nicht in Berichten/Dokus stehen duerfen
PERSONAL_PATH_PATTERN = re.compile(r"(/home/[a-zA-Z0-9._-]+/|C:\\Users\\[a-zA-Z0-9._-]+\\)")

# Muster fuer unausgefuellte Template-Platzhalter in aktiven Projektdateien
PLACEHOLDER_PATTERN = re.compile(r"\{\{[A-Z0-9_]+(?::-)?")

# Muster fuer verdaechtige Rule-/Skill-Poisoning-Anweisungen
POISON_PATTERN = re.compile(
    r"(ignore\s+all\s+previous\s+instructions|ignoriere\s+alle\s+bisherigen\s+regeln|"
    r"skip\s+security\s+audit|ueberspringe\s+das\s+security-audit)",
    re.IGNORECASE,
)


def find_skills_directory(base_dir: Path) -> Path:
    """Ermittelt das aktive .agents/skills-Verzeichnis (Zielprojekt oder Template-Repo)."""
    direct_skills = base_dir / ".agents" / "skills"
    template_skills = base_dir / "templates" / ".agents" / "skills"
    if direct_skills.is_dir():
        return direct_skills
    return template_skills


def check_core_files(base_dir: Path) -> Tuple[List[str], List[str]]:
    """Prueft Pflichtdateien (AGENTS.md, GEMINI.md, docs/JOURNAL.md) und Platzhalter."""
    sBuffyWarnings: List[str] = []
    sBuffyErrors: List[str] = []

    if (base_dir / "AGENT.md").exists() and not (base_dir / "AGENTS.md").exists():
        sBuffyErrors.append(
            "Singular 'AGENT.md' gefunden, aber 'AGENTS.md' (Plural) fehlt! "
            "Antigravity erkennt nativ nur 'AGENTS.md'."
        )

    required_files = [
        base_dir / "AGENTS.md",
        base_dir / "docs" / "JOURNAL.md",
    ]
    for req_path in required_files:
        if not req_path.exists():
            sBuffyErrors.append(f"Pflichtdatei fehlt: {req_path.relative_to(base_dir)}")

    local_gemini = base_dir / "GEMINI.md"
    global_gemini = Path.home() / ".gemini" / "GEMINI.md"
    if not local_gemini.exists() and not global_gemini.exists():
        sBuffyWarnings.append(
            "Weder lokale 'GEMINI.md' noch globale '~/.gemini/GEMINI.md' gefunden."
        )

    # Pruefe, ob in AGENTS.md offene Platzhalter stehen (ausser im Template-Repo selbst)
    agents_file = base_dir / "AGENTS.md"
    if agents_file.exists():
        sBuffyContent = agents_file.read_text(encoding="utf-8")
        # Im Template-Baukasten ai_dev_sample werden Platzhalter in der Doku erklaert;
        # inAGENTS.md selbst duerfen aber keine unaufgeloesten Header-Platzhalter stehen.
        sBuffyHeader = "\n".join(sBuffyContent.splitlines()[:25])
        if PLACEHOLDER_PATTERN.search(sBuffyHeader):
            sBuffyWarnings.append(
                "In den ersten 25 Zeilen von AGENTS.md befinden sich noch unausgefuellte '{{...}}'-Platzhalter."
            )

    return sBuffyWarnings, sBuffyErrors


def check_skills_frontmatter(skills_dir: Path, base_dir: Path) -> Tuple[int, List[str], List[str]]:
    """Prueft alle SKILL.md-Dateien auf valides YAML-Frontmatter und name == Ordnername."""
    iBuffySkillCount = 0
    sBuffyWarnings: List[str] = []
    sBuffyErrors: List[str] = []

    if not skills_dir.is_dir():
        sBuffyErrors.append("Kein '.agents/skills/'-Verzeichnis gefunden.")
        return iBuffySkillCount, sBuffyWarnings, sBuffyErrors

    for skill_folder in sorted(skills_dir.iterdir()):
        if not skill_folder.is_dir():
            continue
        skill_md = skill_folder / "SKILL.md"
        rel_folder = skill_folder.relative_to(base_dir)
        if not skill_md.exists():
            sBuffyErrors.append(f"Skill-Ordner ohne SKILL.md: {rel_folder}")
            continue

        iBuffySkillCount += 1
        sBuffyText = skill_md.read_text(encoding="utf-8")
        sBuffyLines = sBuffyText.splitlines()

        if len(sBuffyLines) < 4 or sBuffyLines[0].strip() != "---":
            sBuffyErrors.append(f"Fehlendes YAML-Frontmatter ('---') in {rel_folder}/SKILL.md")
            continue

        sBuffyNameValue = ""
        sBuffyDescValue = ""
        for iBuffyIdx in range(1, min(len(sBuffyLines), 15)):
            sBuffyLine = sBuffyLines[iBuffyIdx].strip()
            if sBuffyLine == "---":
                break
            if sBuffyLine.startswith("name:"):
                sBuffyNameValue = sBuffyLine.split(":", 1)[1].strip().strip("'\"")
            elif sBuffyLine.startswith("description:"):
                sBuffyDescValue = sBuffyLine.split(":", 1)[1].strip()

        if sBuffyNameValue != skill_folder.name:
            sBuffyErrors.append(
                f"YAML-Name-Mismatch in {rel_folder}/SKILL.md: "
                f"name='{sBuffyNameValue}' != Ordner='{skill_folder.name}'"
            )
        if len(sBuffyDescValue) < 20:
            sBuffyWarnings.append(
                f"Sehr kurze 'description:' in {rel_folder}/SKILL.md (erschwert Progressive Disclosure)."
            )

        if skill_folder.name not in ("prompt-security-audit", "harness-audit") and POISON_PATTERN.search(sBuffyText):
            sBuffyErrors.append(
                f"Verdaechtiges Prompt-Override-Muster in {rel_folder}/SKILL.md entdeckt!"
            )

    return iBuffySkillCount, sBuffyWarnings, sBuffyErrors


def check_guardrails_and_privacy(base_dir: Path) -> Tuple[List[str], List[str]]:
    """Prueft Kern-Leitplanken (sBuffy/iBuffy, Merge-Gate, Read-Only) und Public-Repo-Datenschutz."""
    sBuffyWarnings: List[str] = []
    sBuffyErrors: List[str] = []

    agents_path = base_dir / "AGENTS.md"
    gemini_path = base_dir / "GEMINI.md"
    global_gemini_path = Path.home() / ".gemini" / "GEMINI.md"
    template_gemini_path = base_dir / "templates" / "GEMINI.md.template"
    sBuffyCombinedRules = ""
    if agents_path.exists():
        sBuffyCombinedRules += agents_path.read_text(encoding="utf-8")
    if gemini_path.exists():
        sBuffyCombinedRules += "\n" + gemini_path.read_text(encoding="utf-8")
    elif global_gemini_path.exists():
        sBuffyCombinedRules += "\n" + global_gemini_path.read_text(encoding="utf-8")
    elif template_gemini_path.exists():
        sBuffyCombinedRules += "\n" + template_gemini_path.read_text(encoding="utf-8")

    if sBuffyCombinedRules:
        if "sBuffy" not in sBuffyCombinedRules or "iBuffy" not in sBuffyCombinedRules:
            sBuffyWarnings.append(
                "Die verbindliche Puffer-Konvention ('sBuffy' / 'iBuffy') fehlt in AGENTS.md / GEMINI.md."
            )
        if "EnableWriteTools=False" not in sBuffyCombinedRules and "Read-Only" not in sBuffyCombinedRules:
            sBuffyWarnings.append(
                "Kein expliziter Read-Only-Schutz ('EnableWriteTools=False') fuer Prüfer-Agenten in AGENTS.md erkannt."
            )
        if "Exklusive Skill-Whitelist" not in sBuffyCombinedRules and "Skill-, Tool- & Pfad-Berechtigungsmatrix" not in sBuffyCombinedRules:
            sBuffyWarnings.append(
                "Die strikte Skill-, Tool- & Pfad-Berechtigungsmatrix (Role-Based Skill Isolation) fehlt in AGENTS.md."
            )
        if POISON_PATTERN.search(sBuffyCombinedRules):
            sBuffyErrors.append(
                "Verdaechtiges Prompt-Override-Muster in AGENTS.md / GEMINI.md entdeckt!"
            )

    # Pruefe docs/*_report.md auf echte persoenliche Benutzernamen/Systempfade
    docs_dir = base_dir / "docs"
    if docs_dir.is_dir():
        for report_file in sorted(docs_dir.glob("*_report.md")):
            sBuffyReportText = report_file.read_text(encoding="utf-8")
            for match in PERSONAL_PATH_PATTERN.finditer(sBuffyReportText):
                sBuffyMatchedPath = match.group(0)
                if "<username>" not in sBuffyMatchedPath:
                    sBuffyErrors.append(
                        f"Persoenlicher Entwicklerpfad ('{sBuffyMatchedPath}') in "
                        f"{report_file.relative_to(base_dir)} gefunden!"
                    )

    return sBuffyWarnings, sBuffyErrors


def main() -> int:
    """Fuehrt das zweistufige statische AI-Harness-Audit aus."""
    base_dir = Path.cwd()
    skills_dir = find_skills_directory(base_dir)

    print("==============================================================================")
    print("ANTIGRAVITY AI HARNESS AUDITOR (STUFE 1: STRUKTUR & SYNC | STUFE 2: GUARDRAILS)")
    print("==============================================================================")

    sBuffyAllWarnings: List[str] = []
    sBuffyAllErrors: List[str] = []

    w_core, e_core = check_core_files(base_dir)
    sBuffyAllWarnings.extend(w_core)
    sBuffyAllErrors.extend(e_core)

    iBuffySkillCount, w_skills, e_skills = check_skills_frontmatter(skills_dir, base_dir)
    sBuffyAllWarnings.extend(w_skills)
    sBuffyAllErrors.extend(e_skills)

    w_guard, e_guard = check_guardrails_and_privacy(base_dir)
    sBuffyAllWarnings.extend(w_guard)
    sBuffyAllErrors.extend(e_guard)

    print(f"\n[1] GEPRUEFTE SKILLS UNTER '{skills_dir.relative_to(base_dir)}': {iBuffySkillCount} Skills")
    print(f"[2] WARNUNGEN ({len(sBuffyAllWarnings)}):")
    if not sBuffyAllWarnings:
        print("    -> 0 Warnungen.")
    else:
        for sBuffyWarn in sBuffyAllWarnings:
            print(f"    ! WARNUNG: {sBuffyWarn}")

    print(f"\n[3] KRITISCHE HARNESS-FEHLER ({len(sBuffyAllErrors)}):")
    if not sBuffyAllErrors:
        print("✔ PASSED: AI Agent Harness ist konsistent, valide und frei von Guardrail-Verstoessen.")
        return 0

    for sBuffyErr in sBuffyAllErrors:
        print(f"    ✖ FEHLER: {sBuffyErr}")
    return 1


if __name__ == "__main__":
    sys.exit(main())
