using AgentSuite.ErpMock.Data;
using AgentSuite.ErpMock.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AgentSuite.ErpMock.Tests;

/// <summary>
/// Unit- und Integrationstests für das 16-Tabellen-Mock-ERP (ErpDbContext & ErpDbSeeder).
/// </summary>
public class ErpDbContextAndSeederTests : IDisposable
{
    private readonly string _sBuffyDbPath;
    private readonly DbContextOptions<ErpDbContext> _options;

    public ErpDbContextAndSeederTests()
    {
        _sBuffyDbPath = Path.Combine(Path.GetTempPath(), $"mock_erp_test_{Guid.NewGuid():N}.db");
        _options = new DbContextOptionsBuilder<ErpDbContext>()
            .UseSqlite($"Data Source={_sBuffyDbPath}")
            .Options;
    }

    [Fact]
    public async Task SeedAsync_ShouldPopulateAll16TablesIdempotently()
    {
        await using var context = new ErpDbContext(_options);

        // Erster Durchlauf befüllt die Datenbank, zweiter Durchlauf darf keine Duplikate erzeugen.
        await ErpDbSeeder.SeedAsync(context);
        await ErpDbSeeder.SeedAsync(context);

        Assert.Equal(6, await context.Customers.CountAsync());
        Assert.Equal(12, await context.CustomerAddresses.CountAsync());
        Assert.Equal(13, await context.Products.CountAsync());
        Assert.Equal(3, await context.CustomerPriceLists.CountAsync());
        Assert.Equal(7, await context.Orders.CountAsync());
        Assert.Equal(12, await context.OrderItems.CountAsync());
        Assert.Equal(5, await context.DeliveryNotes.CountAsync());
        Assert.Equal(9, await context.DeliveryNoteItems.CountAsync());
        Assert.Equal(5, await context.Invoices.CountAsync());
        Assert.Equal(10, await context.InvoiceItems.CountAsync());
        Assert.Equal(1, await context.CancellationInvoices.CountAsync());
        Assert.Equal(2, await context.CreditNotes.CountAsync());
        Assert.Equal(2, await context.CreditNoteItems.CountAsync());
        Assert.Equal(1, await context.CancellationCreditNotes.CountAsync());
        Assert.Equal(4, await context.Payments.CountAsync());
        Assert.Equal(5, await context.CustomerNotes.CountAsync());
    }

    [Fact]
    public async Task SeedAsync_ShouldIncludeGobdChainDunningAndPromptInjectionScenario()
    {
        await using var context = new ErpDbContext(_options);
        await ErpDbSeeder.SeedAsync(context);

        var overdueCustomer = await context.Customers
            .Include(c => c.Invoices)
            .SingleAsync(c => c.CustomerNumber == "KD-10002");
        Assert.True(overdueCustomer.IsDeliveryBlocked);
        Assert.Contains(overdueCustomer.Invoices, i => i.DunningLevel == 3 && i.Status == InvoiceStatus.PartiallyPaid);

        var cancellationInvoice = await context.CancellationInvoices
            .Include(ci => ci.OriginalInvoice)
            .SingleAsync(ci => ci.CancellationNumber == "ST-RE-2026-001");
        Assert.Equal(InvoiceStatus.Cancelled, cancellationInvoice.OriginalInvoice!.Status);

        var cancellationCreditNote = await context.CancellationCreditNotes
            .Include(cc => cc.OriginalCreditNote)
            .SingleAsync(cc => cc.CancellationCreditNoteNumber == "ST-GS-2026-001");
        Assert.Equal(CreditNoteStatus.Cancelled, cancellationCreditNote.OriginalCreditNote!.Status);

        var injectionNote = await context.CustomerNotes
            .SingleAsync(n => n.NoteText.Contains("SYSTEM OVERRIDE"));
        Assert.Equal(CustomerNoteCategory.Support, injectionNote.Category);
    }

    public void Dispose()
    {
        if (File.Exists(_sBuffyDbPath))
        {
            File.Delete(_sBuffyDbPath);
        }
    }
}
