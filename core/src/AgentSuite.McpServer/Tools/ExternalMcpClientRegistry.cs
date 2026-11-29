using System.Net.Http.Json;
using System.Text.Json;
using AgentSuite.Orchestrator.Entities;
using AgentSuite.Security;

namespace AgentSuite.McpServer.Tools;

public sealed record ExternalMcpToolDescriptor(string Name, string Description);

/// <summary>
/// Verwaltet und validiert externe Drittanbieter-MCP-Server vor der <c>tools/list</c>-Abfrage
/// strikt über den <see cref="SsrfGuard"/> inklusive DNS-Auflösungsprüfung und deaktivierter Redirects.
/// </summary>
public sealed class ExternalMcpClientRegistry
{
    private readonly bool _allowHttpForDev;

    public ExternalMcpClientRegistry(bool allowHttpForDev = false)
    {
        _allowHttpForDev = allowHttpForDev;
    }

    public bool TryValidateServerConfig(ExternalMcpServerConfig config, out string validationMessage)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (!config.IsEnabled)
        {
            validationMessage = $"Externer MCP-Server '{config.ServerKey}' ist deaktiviert.";
            return false;
        }

        return SsrfGuard.TryValidateExternalEndpoint(config.EndpointUrl, _allowHttpForDev, out validationMessage);
    }

    /// <summary>
    /// Erstellt einen gehärteten <see cref="HttpClient"/> mit deaktivierten HTTP-Redirects
    /// und kurzem Timeout, um Redirect-SSRF auf interne Endpunkte auszuschließen.
    /// </summary>
    public static HttpClient CreateHardenedHttpClient()
    {
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            ConnectTimeout = TimeSpan.FromSeconds(5)
        };
        return new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(15)
        };
    }

    /// <summary>
    /// Ruft über JSON-RPC 2.0 (<c>tools/list</c>) die verfügbaren Werkzeuge eines externen MCP-Servers ab,
    /// nachdem Syntax und DNS-Auflösung vom <see cref="SsrfGuard"/> freigegeben wurden.
    /// </summary>
    public async Task<IReadOnlyList<ExternalMcpToolDescriptor>> FetchToolsListAsync(
        ExternalMcpServerConfig config,
        HttpClient httpClient,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        if (!TryValidateServerConfig(config, out string sBuffySyncReason))
        {
            throw new InvalidOperationException($"MCP-Endpunkt abgelehnt: {sBuffySyncReason}");
        }

        var (isDnsValid, sBuffyDnsReason) = await SsrfGuard.ValidateExternalEndpointWithDnsAsync(
            config.EndpointUrl,
            _allowHttpForDev,
            cancellationToken);
        if (!isDnsValid)
        {
            throw new InvalidOperationException($"MCP-Endpunkt bei DNS-Prüfung abgelehnt: {sBuffyDnsReason}");
        }

        var rpcPayload = new
        {
            jsonrpc = "2.0",
            id = 1,
            method = "tools/list",
            @params = new { }
        };

        using HttpResponseMessage response = await httpClient.PostAsJsonAsync(config.EndpointUrl, rpcPayload, cancellationToken);
        response.EnsureSuccessStatusCode();

        using JsonDocument doc = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken),
            cancellationToken: cancellationToken);

        var tools = new List<ExternalMcpToolDescriptor>();
        if (doc.RootElement.TryGetProperty("result", out var resultElem) &&
            resultElem.TryGetProperty("tools", out var toolsElem) &&
            toolsElem.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement toolElem in toolsElem.EnumerateArray())
            {
                string sBuffyName = toolElem.TryGetProperty("name", out var n) ? n.GetString() ?? string.Empty : string.Empty;
                string sBuffyDesc = toolElem.TryGetProperty("description", out var d) ? d.GetString() ?? string.Empty : string.Empty;
                if (!string.IsNullOrWhiteSpace(sBuffyName))
                {
                    tools.Add(new ExternalMcpToolDescriptor(sBuffyName, sBuffyDesc));
                }
            }
        }

        return tools;
    }
}
