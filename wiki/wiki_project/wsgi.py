"""WSGI-Einstiegspunkt für das Django-Wiki-Projekt."""

import os
from django.core.wsgi import get_wsgi_application

os.environ.setdefault("DJANGO_SETTINGS_MODULE", "wiki_project.settings")
application = get_wsgi_application()
