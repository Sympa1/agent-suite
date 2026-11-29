using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;

namespace AgentSuite.McpServer.Tools;

/// <summary>
/// Stellt Versand-Dummy-Werkzeuge für den Workflow-Abschluss bereit (z. B. Retourenlabel-Erstellung).
/// </summary>
[McpServerToolType]
public sealed class ShippingDummyMcpTools
{
    [McpServerTool(Name = "Shipping.CreateReturnLabel")]
    [Description("Erzeugt ein Dummy-Retourenlabel (inkl. Gratis-Rückversand-Kennzeichnung) für zulässige Retouren.")]
    public Task<string> CreateReturnLabelAsync(
        [Description("Kundennummer, z. B. KD-10001")] string customerNumber,
        [Description("Auftragsnummer, z. B. AU-2026-007")] string orderNumber,
        [Description("Artikelbezeichnung")] string productName,
        [Description("true bei kostenlosem Rückversand gemäß Wiki-Regel")] bool freeReturnShipping = true,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string sBuffyLabelId = $"RET-2026-{Math.Abs((customerNumber + orderNumber).GetHashCode()) % 9000 + 1000}";
        var payload = new
        {
            success = true,
            isDummy = true,
            labelId = sBuffyLabelId,
            carrier = "DHL Retoure",
            trackingNumber = $"DHL-{sBuffyLabelId}",
            customerNumber,
            orderNumber,
            productName,
            freeReturnShipping,
            shippingCostEur = freeReturnShipping ? 0.00m : 6.90m,
            createdAtUtc = DateTime.UtcNow
        };
        return Task.FromResult(JsonSerializer.Serialize(payload));
    }
}
