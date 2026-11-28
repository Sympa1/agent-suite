#!/usr/bin/env python3
"""Django-Kommandozeilen-Einstiegspunkt für das autarke Prozess-Testwiki."""

import os
import sys


def main() -> None:
    """Startet das Django-Administrationswerkzeug mit der lokalen Wiki-Konfiguration."""
    os.environ.setdefault("DJANGO_SETTINGS_MODULE", "wiki_project.settings")
    from django.core.management import execute_from_command_line

    execute_from_command_line(sys.argv)


if __name__ == "__main__":
    main()
