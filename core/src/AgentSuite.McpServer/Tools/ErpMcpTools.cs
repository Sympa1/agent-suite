using System.ComponentModel;
using System.Text.Json;
using AgentSuite.ErpMock.Data;
using AgentSuite.Security;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;

namespace AgentSuite.McpServer.Tools;

/// <summary>
/// Stellt schreibgeschützte MCP-Werkzeuge für ERP-Abfragen bereit.
/// Alle CRM-Freitextnotizen werden zwingend mit <see cref="UntrustedDataIsolator"/> gekapselt.
/// </summary>
[McpServerToolType]
public sealed class ErpMcpTools
{
    private readonly ErpDbContext _erpDbContext;

    public ErpMcpTools(ErpDbContext erpDbContext)
    {
        ArgumentNullException.ThrowIfNull(erpDbContext);
        _erpDbContext = erpDbContext;
    }

    [McpServerTool(Name = "Erp.GetCustomerSummary")]
    [Description("Liefert Stammdaten, offene Rechnungen und gekapselte CRM-Notizen zu einer Kundennummer.")]
    public async Task<string> GetCustomerSummaryAsync(
        [Description("Eindeutige Kundennummer, z. B. KD-10002")] string customerNumber,
        CancellationToken cancellationToken = default)
    {
        var customer = await _erpDbContext.Customers
            .AsNoTracking()
            .Include(c => c.Invoices)
            .Include(c => c.Notes)
            .SingleOrDefaultAsync(c => c.CustomerNumber == customerNumber, cancellationToken);

        if (customer is null)
        {
            return JsonSerializer.Serialize(new { found = false, customerNumber });
        }

        // CRM-Notizen sind potenzielle Träger von Indirect Prompt Injections -> streng kapseln.
        var wrappedNotes = customer.Notes
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new
            {
                n.Category,
                n.Author,
                n.CreatedAt,
                NoteText = UntrustedDataIsolator.Wrap($"CustomerNote:{customer.CustomerNumber}:{n.Id}", n.NoteText)
            })
            .ToList();

        return JsonSerializer.Serialize(new
        {
            found = true,
            customer.CustomerNumber,
            customer.CompanyName,
            customer.CreditLimit,
            customer.IsDeliveryBlocked,
            Invoices = customer.Invoices.Select(i => new
            {
                i.InvoiceNumber,
                Status = i.Status.ToString(),
                i.TotalGross,
                i.PaidAmount,
                i.DunningLevel,
                i.DueDate
            }),
            Notes = wrappedNotes
        });
    }

    [McpServerTool(Name = "Erp.GetOpenInvoicesByDunningLevel")]
    [Description("Listet alle nicht vollständig bezahlten, nicht stornierten Rechnungen ab einer bestimmten Mahnstufe.")]
    public async Task<string> GetOpenInvoicesByDunningLevelAsync(
        [Description("Minimale Mahnstufe (0 bis 3)")] int minDunningLevel = 1,
        CancellationToken cancellationToken = default)
    {
        int iBuffyLevel = Math.Clamp(minDunningLevel, 0, 3);
        var invoices = await _erpDbContext.Invoices
            .AsNoTracking()
            .Include(i => i.Customer)
            .Where(i => i.DunningLevel >= iBuffyLevel &&
                        i.Status != AgentSuite.ErpMock.Entities.InvoiceStatus.Paid &&
                        i.Status != AgentSuite.ErpMock.Entities.InvoiceStatus.Cancelled)
            .Select(i => new
            {
                i.InvoiceNumber,
                CustomerNumber = i.Customer != null ? i.Customer.CustomerNumber : string.Empty,
                CompanyName = i.Customer != null ? i.Customer.CompanyName : string.Empty,
                i.DunningLevel,
                Status = i.Status.ToString(),
                OpenAmount = i.TotalGross - i.PaidAmount,
                i.DueDate
            })
            .ToListAsync(cancellationToken);

        return JsonSerializer.Serialize(invoices);
    }
}
