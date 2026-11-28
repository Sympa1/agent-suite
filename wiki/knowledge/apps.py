"""App-Konfiguration für das Wissensmodul des Django-Testwikis."""

from django.apps import AppConfig


class KnowledgeConfig(AppConfig):
    """Konfiguriert die Django-App `knowledge` mit BigAutoField-Primärschlüsseln."""

    default_auto_field = "django.db.models.BigAutoField"
    name = "knowledge"
    verbose_name = "Wissensdatenbank & Prozessanleitungen"
