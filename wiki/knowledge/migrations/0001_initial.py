"""Initiale Django-Datenbankmigration für `WikiArticle` und `ArticleScreenshot`."""

from django.db import migrations, models
import django.db.models.deletion


class Migration(migrations.Migration):
    """Erstellt die beiden Wiki-Tabellen exakt passend zum EF-Core-Lesemodell."""

    initial = True

    dependencies = []

    operations = [
        migrations.CreateModel(
            name="WikiArticle",
            fields=[
                ("id", models.BigAutoField(auto_created=True, primary_key=True, serialize=False, verbose_name="ID")),
                ("slug", models.SlugField(max_length=120, unique=True)),
                ("title", models.CharField(max_length=200)),
                (
                    "category",
                    models.CharField(
                        choices=[
                            ("ERP", "ERP-Prozesse"),
                            ("Accounting", "Buchhaltung & GoBD"),
                            ("Logistics", "Versand & Logistik"),
                            ("Onboarding", "Einarbeitung"),
                            ("Security", "Sicherheit & Compliance"),
                        ],
                        default="ERP",
                        max_length=32,
                    ),
                ),
                ("summary", models.CharField(max_length=500)),
                ("content_markdown", models.TextField()),
                ("is_published", models.BooleanField(default=True)),
                ("author", models.CharField(max_length=150)),
                ("created_at", models.DateTimeField(auto_now_add=True)),
                ("updated_at", models.DateTimeField(auto_now=True)),
            ],
            options={
                "verbose_name": "Wiki-Artikel",
                "verbose_name_plural": "Wiki-Artikel",
                "db_table": "knowledge_wikiarticle",
                "ordering": ["category", "title"],
            },
        ),
        migrations.CreateModel(
            name="ArticleScreenshot",
            fields=[
                ("id", models.BigAutoField(auto_created=True, primary_key=True, serialize=False, verbose_name="ID")),
                ("image", models.ImageField(upload_to="screenshots/")),
                ("caption", models.CharField(max_length=300)),
                ("sort_order", models.PositiveIntegerField(default=1)),
                ("uploaded_at", models.DateTimeField(auto_now_add=True)),
                (
                    "article",
                    models.ForeignKey(
                        on_delete=django.db.models.deletion.CASCADE,
                        related_name="screenshots",
                        to="knowledge.wikiarticle",
                    ),
                ),
            ],
            options={
                "verbose_name": "Artikel-Screenshot",
                "verbose_name_plural": "Artikel-Screenshots",
                "db_table": "knowledge_articlescreenshot",
                "ordering": ["article_id", "sort_order", "id"],
            },
        ),
    ]
