"""Datenbankmodelle für Prozessanleitungen (`WikiArticle`) und Screenshots (`ArticleScreenshot`)."""

from django.db import models


class WikiArticle(models.Model):
    """Repräsentiert eine redaktionell gepflegte Prozessanleitung im Wissens-Wiki."""

    class Category(models.TextChoices):
        ERP = "ERP", "ERP-Prozesse"
        ACCOUNTING = "Accounting", "Buchhaltung & GoBD"
        LOGISTICS = "Logistics", "Versand & Logistik"
        ONBOARDING = "Onboarding", "Einarbeitung"
        SECURITY = "Security", "Sicherheit & Compliance"

    slug = models.SlugField(max_length=120, unique=True)
    title = models.CharField(max_length=200)
    category = models.CharField(
        max_length=32,
        choices=Category.choices,
        default=Category.ERP,
    )
    summary = models.CharField(max_length=500)
    content_markdown = models.TextField()
    is_published = models.BooleanField(default=True)
    author = models.CharField(max_length=150)
    created_at = models.DateTimeField(auto_now_add=True)
    updated_at = models.DateTimeField(auto_now=True)

    class Meta:
        db_table = "knowledge_wikiarticle"
        ordering = ["category", "title"]
        verbose_name = "Wiki-Artikel"
        verbose_name_plural = "Wiki-Artikel"

    def __str__(self) -> str:
        return f"[{self.category}] {self.title}"


class ArticleScreenshot(models.Model):
    """Repräsentiert einen erklärenden Screenshot zu einem Wiki-Artikel."""

    article = models.ForeignKey(
        WikiArticle,
        on_delete=models.CASCADE,
        related_name="screenshots",
    )
    image = models.ImageField(upload_to="screenshots/")
    caption = models.CharField(max_length=300)
    sort_order = models.PositiveIntegerField(default=1)
    uploaded_at = models.DateTimeField(auto_now_add=True)

    class Meta:
        db_table = "knowledge_articlescreenshot"
        ordering = ["article_id", "sort_order", "id"]
        verbose_name = "Artikel-Screenshot"
        verbose_name_plural = "Artikel-Screenshots"

    def __str__(self) -> str:
        return f"{self.article.slug} (#{self.sort_order}): {self.caption}"
