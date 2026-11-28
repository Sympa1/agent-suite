"""URL-Routing für das autarke Django-Wiki-Admin-Panel und die Headless-JSON-API."""

from django.conf import settings
from django.conf.urls.static import static
from django.contrib import admin
from django.urls import path
from knowledge.views import article_detail_json, article_list_json

urlpatterns = [
    path("admin/", admin.site.urls),
    path("api/articles/", article_list_json, name="wiki-article-list"),
    path("api/articles/<slug:slug>/", article_detail_json, name="wiki-article-detail"),
]

if settings.DEBUG:
    urlpatterns += static(settings.MEDIA_URL, document_root=settings.MEDIA_ROOT)
