using System.Text.Json;
using AgentSuite.Orchestrator.Entities;
using AgentSuite.Security;
using AgentSuite.Security.Policies;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

namespace AgentSuite.Orchestrator;

/// <summary>
/// Steuert die sichere Semantic-Kernel-Ausführung einer Agenten-Persona inklusive strikter
/// System/User-Rollentrennung, Tool-Whitelisting und Human-in-the-Loop-Policy.
/// </summary>
public sealed class AgentChatService
{
    private static readonly IReadOnlySet<string> DefaultApprovalRequiredTools = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Erp.ReleaseDeliveryBlock",
        "Erp.CreateCancellationInvoice",
        "ReleaseDeliveryBlock",
        "CreateCancellationInvoice"
    };

    /// <summary>
    /// Parst die JSON-Tool-Whitelist einer Persona typsicher in ein unveränderliches Set.
    /// </summary>
    public static IReadOnlySet<string> ParseAllowedTools(string? allowedToolsJson)
    {
        if (string.IsNullOrWhiteSpace(allowedToolsJson))
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        List<string>? parsed = JsonSerializer.Deserialize<List<string>>(allowedToolsJson);
        return parsed is null
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(parsed.Where(s => !string.IsNullOrWhiteSpace(s)), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Erzeugt eine verbindliche <see cref="AgentExecutionPolicy"/> für die aktive Persona
    /// und verknüpft kritische Schreibwerkzeuge mit dem <see cref="ApprovalPolicyService"/>.
    /// </summary>
    public static AgentExecutionPolicy BuildPolicy(
        AgentPersona persona,
        ApprovalPolicyService approvalService,
        Action<string, string, bool, string>? auditCallback = null)
    {
        ArgumentNullException.ThrowIfNull(persona);
        ArgumentNullException.ThrowIfNull(approvalService);

        IReadOnlySet<string> allowed = ParseAllowedTools(persona.AllowedToolsJson);
        return new AgentExecutionPolicy(
            PersonaName: persona.DisplayName,
            AllowedToolNames: allowed,
            ApprovalRequiredToolNames: DefaultApprovalRequiredTools,
            ApprovalCallback: (personaName, toolName, _) =>
            {
                // Schreibaktionen erzeugen eine explizite Freigabeanfrage und werden bis zur
                // Operator-Entscheidung blockiert (False), statt still durchzulaufen.
                approvalService.CreateRequest(personaName, toolName, $"Automatische Anfrage aus Chat-Sitzung für '{toolName}'");
                return Task.FromResult(false);
            },
            AuditCallback: auditCallback);
    }

    /// <summary>
    /// Führt einen Prompt über Semantic Kernel + Ollama mit getrennten System-/User-Nachrichten aus.
    /// Warum: System-Anweisungen und Benutzereingaben dürfen niemals per String-Konkatenation vermischt werden.
    /// </summary>
    public async Task<string> ExecuteWithLiveOllamaAsync(
        AgentPersona persona,
        string userMessage,
        string ollamaEndpoint,
        ApprovalPolicyService approvalService,
        IEnumerable<KernelPlugin>? plugins = null,
        Action<string, string, bool, string>? auditCallback = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(persona);

        AgentExecutionPolicy policy = BuildPolicy(persona, approvalService, auditCallback);
        Kernel kernel = SemanticKernelHostFactory.CreateLocalOllamaKernel(
            ollamaEndpoint,
            persona.ModelName,
            () => policy);

        if (plugins is not null)
        {
            foreach (KernelPlugin plugin in plugins)
            {
                kernel.Plugins.Add(plugin);
            }
        }

        var chatHistory = new ChatHistory();
        chatHistory.AddSystemMessage(persona.SystemPrompt);
        chatHistory.AddUserMessage(UntrustedDataIsolator.Wrap("UserPrompt", userMessage));

        var settings = new PromptExecutionSettings
        {
            FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
        };

        IChatCompletionService chatService = kernel.GetRequiredService<IChatCompletionService>();
        ChatMessageContent response = await chatService.GetChatMessageContentAsync(
            chatHistory,
            executionSettings: settings,
            kernel: kernel,
            cancellationToken: cancellationToken);

        return response.Content ?? string.Empty;
    }
}
