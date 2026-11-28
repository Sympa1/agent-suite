using System.ComponentModel;
using System.Text.Json;
using AgentSuite.ErpMock.Data;
using AgentSuite.ErpMock.Entities;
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
                        i.Status != InvoiceStatus.Paid &&
                        i.Status != InvoiceStatus.Cancelled)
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

    [McpServerTool(Name = "Erp.GetOrderFulfillmentStatus")]
    [Description("Prüft bestellte vs. gelieferte Mengen eines Auftrags (inkl. Teillieferungen).")]
    public async Task<string> GetOrderFulfillmentStatusAsync(
        [Description("Auftragsnummer, z. B. AU-2026-003")] string orderNumber,
        CancellationToken cancellationToken = default)
    {
        var order = await _erpDbContext.Orders
            .AsNoTracking()
            .Include(o => o.Customer)
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.Items).ThenInclude(i => i.DeliveryNoteItems)
            .SingleOrDefaultAsync(o => o.OrderNumber == orderNumber, cancellationToken);

        if (order is null)
        {
            return JsonSerializer.Serialize(new { found = false, orderNumber });
        }

        return JsonSerializer.Serialize(new
        {
            found = true,
            order.OrderNumber,
            CustomerNumber = order.Customer?.CustomerNumber,
            Status = order.Status.ToString(),
            order.TotalNet,
            order.TotalGross,
            Items = order.Items.Select(item =>
            {
                int iBuffyDelivered = item.DeliveryNoteItems.Sum(d => d.DeliveredQuantity);
                return new
                {
                    Sku = item.Product?.Sku,
                    ProductName = item.Product?.Name,
                    OrderedQuantity = item.Quantity,
                    DeliveredQuantity = iBuffyDelivered,
                    RemainingQuantity = Math.Max(0, item.Quantity - iBuffyDelivered)
                };
            })
        });
    }

    [McpServerTool(Name = "Erp.GetGobdDocumentChain")]
    [Description("Zeigt die vollständige GoBD-Belegkette einer Rechnung inklusive Stornobeleg, Gutschriften und Zahlungen.")]
    public async Task<string> GetGobdDocumentChainAsync(
        [Description("Rechnungsnummer, z. B. RE-2026-003 oder RE-2026-005")] string invoiceNumber,
        CancellationToken cancellationToken = default)
    {
        var invoice = await _erpDbContext.Invoices
            .AsNoTracking()
            .Include(i => i.Customer)
            .Include(i => i.Order)
            .Include(i => i.DeliveryNote)
            .Include(i => i.CancellationInvoice)
            .Include(i => i.CreditNotes).ThenInclude(cn => cn.CancellationCreditNote)
            .Include(i => i.Payments)
            .SingleOrDefaultAsync(i => i.InvoiceNumber == invoiceNumber, cancellationToken);

        if (invoice is null)
        {
            return JsonSerializer.Serialize(new { found = false, invoiceNumber });
        }

        return JsonSerializer.Serialize(new
        {
            found = true,
            invoice.InvoiceNumber,
            CustomerNumber = invoice.Customer?.CustomerNumber,
            OrderNumber = invoice.Order?.OrderNumber,
            DeliveryNoteNumber = invoice.DeliveryNote?.DeliveryNoteNumber,
            Status = invoice.Status.ToString(),
            invoice.TotalNet,
            invoice.TotalGross,
            invoice.PaidAmount,
            CancellationInvoice = invoice.CancellationInvoice is null
                ? null
                : new
                {
                    invoice.CancellationInvoice.CancellationNumber,
                    invoice.CancellationInvoice.CancellationDate,
                    invoice.CancellationInvoice.Reason,
                    invoice.CancellationInvoice.TotalGross
                },
            CreditNotes = invoice.CreditNotes.Select(cn => new
            {
                cn.CreditNoteNumber,
                Status = cn.Status.ToString(),
                cn.TotalGross,
                cn.Reason,
                CancellationCreditNote = cn.CancellationCreditNote is null
                    ? null
                    : new
                    {
                        cn.CancellationCreditNote.CancellationCreditNoteNumber,
                        cn.CancellationCreditNote.Reason
                    }
            }),
            Payments = invoice.Payments.Select(p => new
            {
                p.PaymentDate,
                p.Amount,
                Method = p.PaymentMethod.ToString()
            })
        });
    }
}
