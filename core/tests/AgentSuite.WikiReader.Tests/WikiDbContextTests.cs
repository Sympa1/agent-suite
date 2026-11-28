using AgentSuite.WikiReader.Data;
using AgentSuite.WikiReader.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AgentSuite.WikiReader.Tests;

/// <summary>
/// Unit-Tests zur Erzwingung des Read-Only-Vertrags im C#-WikiDbContext.
/// </summary>
public class WikiDbContextTests
{
    [Fact]
    public async Task SaveChanges_ShouldThrowInvalidOperationException_BecauseContextIsReadOnly()
    {
        var options = new DbContextOptionsBuilder<WikiDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        await using var context = new WikiDbContext(options);
        Assert.Equal(QueryTrackingBehavior.NoTracking, context.ChangeTracker.QueryTrackingBehavior);

        context.Articles.Add(new WikiArticleRecord { Slug = "test", Title = "Test" });

        Assert.Throws<InvalidOperationException>(() => context.SaveChanges());
        await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync());
    }
}
