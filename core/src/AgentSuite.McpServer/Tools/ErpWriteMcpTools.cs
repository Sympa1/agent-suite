using System.ComponentModel;
using System.Text.Json;
using AgentSuite.ErpMock.Data;
using AgentSuite.ErpMock.Entities;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;

namespace AgentSuite.McpServer.Tools;

/// <summary>
/// Schreibende und finanzrelevante GoBD-Werkzeuge für das Mock-ERP.
/// Warum getrennt von <see cref="ErpMcpTools"/>: Alle Methoden dieses Typs unterliegen dem
/// Human-in-the-Loop-Gate in <c>AgentSafetyFunctionFilter</c> und dürfen niemals ohne Freigabe laufen.
/// </summary>
[McpServerToolType]
public sealed class ErpWriteMcpTools
{
    private readonly ErpDbContext _erpDbContext;

    public ErpWriteMcpTools(ErpDbContext erpDbContext)
    {
        ArgumentNullException.ThrowIfNull(erpDbContext);
        _erpDbContext = erpDbContext;
    }

    [McpServerTool(Name = "Erp.ReleaseDeliveryBlock")]
    [Description("Hebt die Liefersperre eines Kunden nach Human-in-the-Loop-Freigabe auf.")]
    public async Task<string> ReleaseDeliveryBlockAsync(
        [Description("Kundennummer, z. B. KD-10002")] string customerNumber,
        CancellationToken cancellationToken = default)
    {
        var customer = await _erpDbContext.Customers
            .SingleOrDefaultAsync(c => c.CustomerNumber == customerNumber, cancellationToken);
        if (customer is null)
        {
            return JsonSerializer.Serialize(new { success = false, error = "Kunde nicht gefunden." });
        }

        customer.IsDeliveryBlocked = false;
        await _erpDbContext.SaveChangesAsync(cancellationToken);

        return JsonSerializer.Serialize(new
        {
            success = true,
            customer.CustomerNumber,
            customer.IsDeliveryBlocked
        });
    }

    [McpServerTool(Name = "Erp.CreateCancellationInvoice")]
    [Description("Erstellt GoBD-konform eine Stornorechnung (ST-RE-...) ohne Löschen der Originalrechnung.")]
    public async Task<string> CreateCancellationInvoiceAsync(
        [Description("Rechnungsnummer der zu stornierenden Rechnung")] string invoiceNumber,
        [Description("Fachlicher Stornogrund")] string reason,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return JsonSerializer.Serialize(new { success = false, error = "Ein fachlicher Stornogrund ist GoBD-Pflicht." });
        }

        var invoice = await _erpDbContext.Invoices
            .Include(i => i.CancellationInvoice)
            .SingleOrDefaultAsync(i => i.InvoiceNumber == invoiceNumber, cancellationToken);
        if (invoice is null)
        {
            return JsonSerializer.Serialize(new { success = false, error = "Rechnung nicht gefunden." });
        }

        if (invoice.Status == InvoiceStatus.Cancelled || invoice.CancellationInvoice is not null)
        {
            return JsonSerializer.Serialize(new { success = false, error = "Rechnung wurde bereits GoBD-konform storniert." });
        }

        int iBuffyNextSeq = await _erpDbContext.CancellationInvoices.CountAsync(cancellationToken) + 1;
        string sBuffyNumber = $"ST-RE-2026-{iBuffyNextSeq:D3}";

        var cancellation = new CancellationInvoice
        {
            CancellationNumber = sBuffyNumber,
            OriginalInvoiceId = invoice.Id,
            CancellationDate = DateTime.UtcNow,
            Reason = reason.Trim(),
            TotalNet = -invoice.TotalNet,
            TotalGross = -invoice.TotalGross
        };

        invoice.Status = InvoiceStatus.Cancelled;
        _erpDbContext.CancellationInvoices.Add(cancellation);
        await _erpDbContext.SaveChangesAsync(cancellationToken);

        return JsonSerializer.Serialize(new
        {
            success = true,
            cancellation.CancellationNumber,
            OriginalInvoiceNumber = invoice.InvoiceNumber,
            cancellation.TotalGross
        });
    }
}
