"""Schreibgeschützte Headless-JSON-Endpunkte für das autarke Django-Testwiki."""

from django.db.models import Q
from django.http import HttpRequest, JsonResponse
from django.shortcuts import get_object_or_404
from django.views.decorators.http import require_GET

from .models import WikiArticle


@require_GET
def article_list_json(request: HttpRequest) -> JsonResponse:
    """Liefert alle veröffentlichten Wiki-Artikel optional gefiltert nach Suchbegriff `q`."""
    sBuffyQuery = request.GET.get("q", "").strip()
    queryset = WikiArticle.objects.filter(is_published=True).prefetch_related("screenshots")
    if sBuffyQuery:
        queryset = queryset.filter(
            Q(title__icontains=sBuffyQuery)
            | Q(summary__icontains=sBuffyQuery)
            | Q(content_markdown__icontains=sBuffyQuery)
        )

    articles = [
        {
            "slug": article.slug,
            "title": article.title,
            "category": article.category,
            "summary": article.summary,
            "author": article.author,
            "updated_at": article.updated_at.isoformat(),
            "screenshot_count": article.screenshots.count(),
        }
        for article in queryset
    ]
    return JsonResponse({"count": len(articles), "articles": articles})


@require_GET
def article_detail_json(request: HttpRequest, slug: str) -> JsonResponse:
    """Liefert den vollständigen Markdown-Inhalt und Screenshot-Pfade eines veröffentlichten Artikels."""
    article = get_object_or_404(
        WikiArticle.objects.prefetch_related("screenshots"),
        slug=slug,
        is_published=True,
    )
    return JsonResponse(
        {
            "slug": article.slug,
            "title": article.title,
            "category": article.category,
            "summary": article.summary,
            "content_markdown": article.content_markdown,
            "author": article.author,
            "updated_at": article.updated_at.isoformat(),
            "screenshots": [
                {
                    "sort_order": shot.sort_order,
                    "image": str(shot.image),
                    "caption": shot.caption,
                }
                for shot in article.screenshots.all()
            ],
        }
    )
