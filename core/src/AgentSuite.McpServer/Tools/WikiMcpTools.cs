using System.ComponentModel;
using System.Text.Json;
using AgentSuite.Security;
using AgentSuite.WikiReader.Data;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;

namespace AgentSuite.McpServer.Tools;

/// <summary>
/// Stellt schreibgeschützte MCP-Suchwerkzeuge für das entkoppelte Django-Wiki bereit.
/// Alle Markdown-Inhalte werden als untrusted in <c>&lt;untrusted_data&gt;</c> gekapselt.
/// </summary>
[McpServerToolType]
public sealed class WikiMcpTools
{
    private readonly WikiDbContext _wikiDbContext;

    public WikiMcpTools(WikiDbContext wikiDbContext)
    {
        ArgumentNullException.ThrowIfNull(wikiDbContext);
        _wikiDbContext = wikiDbContext;
    }

    [McpServerTool(Name = "Wiki.SearchProcessGuides")]
    [Description("Durchsucht veröffentlichte Prozessanleitungen im Django-Wiki schreibgeschützt.")]
    public async Task<string> SearchProcessGuidesAsync(
        [Description("Suchbegriff im Titel, Zusammenfassung oder Markdown-Text")] string query,
        CancellationToken cancellationToken = default)
    {
        string sBuffyQuery = (query ?? string.Empty).Trim();
        var articles = await _wikiDbContext.Articles
            .Include(a => a.Screenshots)
            .Where(a => a.IsPublished &&
                        (string.IsNullOrEmpty(sBuffyQuery) ||
                         EF.Functions.Like(a.Title, $"%{sBuffyQuery}%") ||
                         EF.Functions.Like(a.Summary, $"%{sBuffyQuery}%") ||
                         EF.Functions.Like(a.ContentMarkdown, $"%{sBuffyQuery}%")))
            .OrderBy(a => a.Category)
            .ThenBy(a => a.Title)
            .Take(10)
            .ToListAsync(cancellationToken);

        var payload = articles.Select(a => new
        {
            a.Slug,
            a.Title,
            a.Category,
            Summary = UntrustedDataIsolator.Wrap($"WikiSummary:{a.Slug}", a.Summary),
            ContentMarkdown = UntrustedDataIsolator.Wrap($"WikiArticle:{a.Slug}", a.ContentMarkdown),
            Screenshots = a.Screenshots.OrderBy(s => s.SortOrder).Select(s => new { s.Image, s.Caption })
        });

        return JsonSerializer.Serialize(payload);
    }
}
