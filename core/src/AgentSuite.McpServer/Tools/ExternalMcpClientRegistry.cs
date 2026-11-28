using AgentSuite.Orchestrator.Entities;
using AgentSuite.Security;

namespace AgentSuite.McpServer.Tools;

/// <summary>
/// Verwaltet und validiert externe Drittanbieter-MCP-Server vor der <c>tools/list</c>-Abfrage
/// strikt über den <see cref="SsrfGuard"/>.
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
}
