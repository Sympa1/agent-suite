using Microsoft.SemanticKernel;

namespace AgentSuite.Security;

/// <summary>
/// Repräsentiert den Sicherheitskontext einer aktiven Agenten-Sitzung für Tool-Whitelisting
/// und Human-in-the-Loop-Freigaben.
/// </summary>
public sealed record AgentExecutionPolicy(
    string PersonaName,
    IReadOnlySet<string> AllowedToolNames,
    IReadOnlySet<string> ApprovalRequiredToolNames,
    Func<string, string, CancellationToken, Task<bool>>? ApprovalCallback = null,
    Action<string, string, bool, string>? AuditCallback = null
);

/// <summary>
/// Runtime-Türsteher für Microsoft Semantic Kernel (<see cref="IFunctionInvocationFilter"/>).
/// Erzwingt vor jedem Funktionsaufruf sowohl das Rollen-Whitelisting als auch die
/// Human-in-the-Loop-Freigabe für schreibende oder finanzrelevante Aktionen.
/// </summary>
public sealed class AgentSafetyFunctionFilter : IFunctionInvocationFilter
{
    private readonly Func<AgentExecutionPolicy> _policyAccessor;

    public AgentSafetyFunctionFilter(Func<AgentExecutionPolicy> policyAccessor)
    {
        ArgumentNullException.ThrowIfNull(policyAccessor);
        _policyAccessor = policyAccessor;
    }

    public async Task OnFunctionInvocationAsync(FunctionInvocationContext context, Func<FunctionInvocationContext, Task> next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        AgentExecutionPolicy policy = _policyAccessor();
        string sBuffyToolName = string.IsNullOrWhiteSpace(context.Function.PluginName)
            ? context.Function.Name
            : $"{context.Function.PluginName}.{context.Function.Name}";

        // 1. Strikte Persona-Whitelist prüfen
        if (!policy.AllowedToolNames.Contains(sBuffyToolName) && !policy.AllowedToolNames.Contains(context.Function.Name))
        {
            string sBuffyDenyReason = $"Tool '{sBuffyToolName}' ist für Persona '{policy.PersonaName}' nicht freigegeben.";
            policy.AuditCallback?.Invoke(policy.PersonaName, sBuffyToolName, false, sBuffyDenyReason);
            throw new UnauthorizedAccessException(sBuffyDenyReason);
        }

        // 2. Human-in-the-Loop-Gate für kritische Schreib- und Finanzwerkzeuge
        bool requiresApproval = policy.ApprovalRequiredToolNames.Contains(sBuffyToolName)
            || policy.ApprovalRequiredToolNames.Contains(context.Function.Name);
        if (requiresApproval)
        {
            if (policy.ApprovalCallback is null)
            {
                string sBuffyNoApproval = $"Human-in-the-Loop-Freigabe erforderlich für '{sBuffyToolName}', aber kein Freigabe-Handler registriert.";
                policy.AuditCallback?.Invoke(policy.PersonaName, sBuffyToolName, false, sBuffyNoApproval);
                throw new InvalidOperationException(sBuffyNoApproval);
            }

            bool approved = await policy.ApprovalCallback(policy.PersonaName, sBuffyToolName, context.CancellationToken);
            if (!approved)
            {
                string sBuffyRejected = $"Aktion '{sBuffyToolName}' wurde im Human-in-the-Loop-Dialog abgelehnt.";
                policy.AuditCallback?.Invoke(policy.PersonaName, sBuffyToolName, false, sBuffyRejected);
                throw new OperationCanceledException(sBuffyRejected);
            }
        }

        policy.AuditCallback?.Invoke(policy.PersonaName, sBuffyToolName, true, "Freigegeben und ausgeführt.");
        await next(context);
    }
}
