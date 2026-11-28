namespace AgentSuite.WikiReader.Entities;

/// <summary>
/// Schreibgeschütztes Lesemodell für eine redaktionelle Prozessanleitung aus dem Django-Wiki (`knowledge_wikiarticle`).
/// </summary>
public class WikiArticleRecord
{
    public long Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string ContentMarkdown { get; set; } = string.Empty;
    public bool IsPublished { get; set; }
    public string Author { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<ArticleScreenshotRecord> Screenshots { get; set; } = new List<ArticleScreenshotRecord>();
}

/// <summary>
/// Schreibgeschütztes Lesemodell für einen Screenshot zu einem Wiki-Artikel (`knowledge_articlescreenshot`).
/// </summary>
public class ArticleScreenshotRecord
{
    public long Id { get; set; }
    public long ArticleId { get; set; }
    public string Image { get; set; } = string.Empty;
    public string Caption { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public DateTime UploadedAt { get; set; }

    public WikiArticleRecord? Article { get; set; }
}
