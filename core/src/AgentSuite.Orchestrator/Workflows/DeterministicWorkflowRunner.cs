using System.Text.Json;

namespace AgentSuite.Orchestrator.Workflows;

/// <summary>
/// Repräsentiert einen einzelnen typisierten Schritt innerhalb eines JSON-Workflows.
/// </summary>
public sealed record WorkflowStepDefinition(
    string StepId,
    string Action,
    Dictionary<string, string>? Parameters = null
);

/// <summary>
/// Ergebnisprotokoll eines deterministisch ausgeführten Workflows.
/// </summary>
public sealed record WorkflowExecutionResult(
    string WorkflowKey,
    bool Succeeded,
    IReadOnlyList<WorkflowStepResult> StepResults
);

public sealed record WorkflowStepResult(
    string StepId,
    string Action,
    bool Succeeded,
    string Output
);

/// <summary>
/// Führt JSON-definierte Workflows deterministisch über eine explizit registrierte Handler-Tabelle aus.
/// Warum: Vermeidet unsichere Reflection sowie dynamische Code-Ausführung (<c>eval</c>) gemäß AGENTS.md.
/// </summary>
public sealed class DeterministicWorkflowRunner
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly Dictionary<string, Func<IReadOnlyDictionary<string, string>, CancellationToken, Task<string>>> _handlers =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Registriert eine sichere, typisierte Aktion unter ihrem eindeutigen Aktionsnamen.
    /// </summary>
    public void RegisterAction(
        string actionName,
        Func<IReadOnlyDictionary<string, string>, CancellationToken, Task<string>> handler)
    {
        if (string.IsNullOrWhiteSpace(actionName))
        {
            throw new ArgumentException("Der Aktionsname darf nicht leer sein.", nameof(actionName));
        }

        ArgumentNullException.ThrowIfNull(handler);
        _handlers[actionName.Trim()] = handler;
    }

    /// <summary>
    /// Deserialisiert die JSON-Schritte und führt sie strikt sequenziell gegen die registrierten Handler aus.
    /// </summary>
    public async Task<WorkflowExecutionResult> ExecuteAsync(
        string workflowKey,
        string stepsJson,
        CancellationToken cancellationToken = default)
    {
        List<WorkflowStepDefinition>? steps = JsonSerializer.Deserialize<List<WorkflowStepDefinition>>(stepsJson, JsonOptions);
        if (steps is null || steps.Count == 0)
        {
            throw new InvalidOperationException($"Workflow '{workflowKey}' enthält keine ausführbaren Schritte.");
        }

        var results = new List<WorkflowStepResult>(steps.Count);
        foreach (WorkflowStepDefinition step in steps)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!_handlers.TryGetValue(step.Action, out var handler))
            {
                results.Add(new WorkflowStepResult(
                    step.StepId,
                    step.Action,
                    false,
                    $"Unbekannte oder nicht freigegebene Workflow-Aktion '{step.Action}'."));
                return new WorkflowExecutionResult(workflowKey, false, results);
            }

            IReadOnlyDictionary<string, string> stepParams = step.Parameters is not null
                ? step.Parameters
                : new Dictionary<string, string>();
            string sBuffyOutput = await handler(stepParams, cancellationToken);
            results.Add(new WorkflowStepResult(step.StepId, step.Action, true, sBuffyOutput));
        }

        return new WorkflowExecutionResult(workflowKey, true, results);
    }
}
