"""Django-Admin-Konfiguration für Prozessanleitungen und Inline-Screenshots."""

from django.contrib import admin
from .models import ArticleScreenshot, WikiArticle


class ArticleScreenshotInline(admin.TabularInline):
    """Ermöglicht das direkte Hochladen und Sortieren von Screenshots im Artikel-Formular."""

    model = ArticleScreenshot
    extra = 1
    fields = ("sort_order", "image", "caption")


@admin.register(WikiArticle)
class WikiArticleAdmin(admin.ModelAdmin):
    """Redaktionelle Verwaltungsoberfläche für Wiki-Prozessanleitungen."""

    list_display = ("title", "slug", "category", "is_published", "author", "updated_at")
    list_filter = ("category", "is_published")
    search_fields = ("title", "slug", "summary", "content_markdown", "author")
    prepopulated_fields = {"slug": ("title",)}
    inlines = [ArticleScreenshotInline]


@admin.register(ArticleScreenshot)
class ArticleScreenshotAdmin(admin.ModelAdmin):
    """Separate Übersicht aller hochgeladenen Artikel-Screenshots."""

    list_display = ("article", "sort_order", "caption", "image", "uploaded_at")
    list_filter = ("article__category",)
    search_fields = ("caption", "article__title", "article__slug")
