using System.Text.Json;

namespace AgentSuite.Orchestrator.Workflows;

/// <summary>
/// Repräsentiert einen einzelnen typisierten Schritt innerhalb eines linearen JSON-Workflows.
/// </summary>
public sealed record WorkflowStepDefinition(
    string StepId,
    string Action,
    Dictionary<string, string>? Parameters = null
);

/// <summary>
/// Repräsentiert einen Knoten (Node) in einem n8n-artigen Workflow-Graphen.
/// </summary>
public sealed record WorkflowNodeDefinition(
    string Id,
    string Type,
    string Label,
    string? Action = null,
    Dictionary<string, string>? Parameters = null,
    string? ConditionContains = null,
    double X = 0,
    double Y = 0
);

/// <summary>
/// Repräsentiert eine gerichtete Verbindung (Edge) zwischen zwei Workflow-Knoten.
/// </summary>
public sealed record WorkflowEdgeDefinition(
    string Id,
    string SourceNodeId,
    string SourcePort,
    string TargetNodeId
);

public sealed record WorkflowGraphDefinition(
    List<WorkflowNodeDefinition> Nodes,
    List<WorkflowEdgeDefinition> Edges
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
/// Führt sowohl lineare Schrittlisten als auch n8n-artige Node-Graph-Workflows deterministisch
/// über eine explizit registrierte Handler-Tabelle aus.
/// Warum: Vermeidet unsichere Reflection sowie dynamische Code-Ausführung (<c>eval</c>) gemäß AGENTS.md.
/// </summary>
public sealed class DeterministicWorkflowRunner
{
    private const int MaxGraphSteps = 50;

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
    /// Erkennt automatisch zwischen linearem Array-JSON und n8n-Node-Graph-JSON und führt deterministisch aus.
    /// </summary>
    public async Task<WorkflowExecutionResult> ExecuteAsync(
        string workflowKey,
        string stepsJson,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(stepsJson))
        {
            throw new InvalidOperationException($"Workflow '{workflowKey}' enthält keine Definition.");
        }

        string sBuffyTrimmed = stepsJson.TrimStart();
        if (sBuffyTrimmed.StartsWith('{'))
        {
            WorkflowGraphDefinition? graph = JsonSerializer.Deserialize<WorkflowGraphDefinition>(stepsJson, JsonOptions);
            if (graph is null || graph.Nodes.Count == 0)
            {
                throw new InvalidOperationException($"Workflow-Graph '{workflowKey}' enthält keine Knoten.");
            }

            return await ExecuteGraphAsync(workflowKey, graph, cancellationToken);
        }

        List<WorkflowStepDefinition>? steps = JsonSerializer.Deserialize<List<WorkflowStepDefinition>>(stepsJson, JsonOptions);
        if (steps is null || steps.Count == 0)
        {
            throw new InvalidOperationException($"Workflow '{workflowKey}' enthält keine ausführbaren Schritte.");
        }

        return await ExecuteLinearAsync(workflowKey, steps, cancellationToken);
    }

    private async Task<WorkflowExecutionResult> ExecuteLinearAsync(
        string workflowKey,
        IReadOnlyList<WorkflowStepDefinition> steps,
        CancellationToken cancellationToken)
    {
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

    private async Task<WorkflowExecutionResult> ExecuteGraphAsync(
        string workflowKey,
        WorkflowGraphDefinition graph,
        CancellationToken cancellationToken)
    {
        Dictionary<string, WorkflowNodeDefinition> nodeMap = graph.Nodes.ToDictionary(n => n.Id, StringComparer.Ordinal);
        HashSet<string> targetIds = graph.Edges.Select(e => e.TargetNodeId).ToHashSet(StringComparer.Ordinal);

        WorkflowNodeDefinition? currentNode =
            graph.Nodes.FirstOrDefault(n => n.Type.Equals("trigger", StringComparison.OrdinalIgnoreCase))
            ?? graph.Nodes.FirstOrDefault(n => !targetIds.Contains(n.Id))
            ?? graph.Nodes[0];

        var results = new List<WorkflowStepResult>();
        var visitedCount = new Dictionary<string, int>(StringComparer.Ordinal);
        string sBuffyLastOutput = string.Empty;
        int iBuffySteps = 0;

        while (currentNode is not null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            iBuffySteps++;
            if (iBuffySteps > MaxGraphSteps)
            {
                results.Add(new WorkflowStepResult(
                    currentNode.Id,
                    currentNode.Type,
                    false,
                    $"Maximale Graph-Schrittzahl ({MaxGraphSteps}) überschritten (Zyklusschutz)."));
                return new WorkflowExecutionResult(workflowKey, false, results);
            }

            visitedCount[currentNode.Id] = visitedCount.GetValueOrDefault(currentNode.Id) + 1;
            if (visitedCount[currentNode.Id] > 1)
            {
                results.Add(new WorkflowStepResult(
                    currentNode.Id,
                    currentNode.Type,
                    false,
                    $"Zyklus im Workflow-Graphen an Knoten '{currentNode.Id}' erkannt."));
                return new WorkflowExecutionResult(workflowKey, false, results);
            }

            string sBuffyPortToFollow = "out";
            string sBuffyNodeType = currentNode.Type.ToLowerInvariant();

            switch (sBuffyNodeType)
            {
                case "trigger":
                    results.Add(new WorkflowStepResult(currentNode.Id, "Trigger", true, $"Gestartet: {currentNode.Label}"));
                    break;

                case "action":
                    string sBuffyAction = currentNode.Action ?? string.Empty;
                    if (!_handlers.TryGetValue(sBuffyAction, out var handler))
                    {
                        results.Add(new WorkflowStepResult(
                            currentNode.Id,
                            sBuffyAction,
                            false,
                            $"Unbekannte oder nicht freigegebene Workflow-Aktion '{sBuffyAction}'."));
                        return new WorkflowExecutionResult(workflowKey, false, results);
                    }

                    IReadOnlyDictionary<string, string> nodeParams = currentNode.Parameters is not null
                        ? currentNode.Parameters
                        : new Dictionary<string, string>();
                    sBuffyLastOutput = await handler(nodeParams, cancellationToken);
                    results.Add(new WorkflowStepResult(currentNode.Id, sBuffyAction, true, sBuffyLastOutput));
                    break;

                case "condition":
                    string sBuffyNeedle = currentNode.ConditionContains ?? string.Empty;
                    bool conditionMatched = !string.IsNullOrEmpty(sBuffyNeedle)
                        && sBuffyLastOutput.Contains(sBuffyNeedle, StringComparison.OrdinalIgnoreCase);
                    sBuffyPortToFollow = conditionMatched ? "true" : "false";
                    results.Add(new WorkflowStepResult(
                        currentNode.Id,
                        $"IF({sBuffyNeedle})",
                        true,
                        $"Verzweigung -> {sBuffyPortToFollow}"));
                    break;

                case "approval":
                    results.Add(new WorkflowStepResult(
                        currentNode.Id,
                        "HumanInTheLoop",
                        true,
                        $"Freigabe-Gate '{currentNode.Label}' erreicht (wartet auf Operator)."));
                    return new WorkflowExecutionResult(workflowKey, true, results);

                case "output":
                    results.Add(new WorkflowStepResult(currentNode.Id, "Output", true, sBuffyLastOutput));
                    return new WorkflowExecutionResult(workflowKey, true, results);

                default:
                    results.Add(new WorkflowStepResult(
                        currentNode.Id,
                        currentNode.Type,
                        false,
                        $"Nicht unterstützter Knotentyp '{currentNode.Type}'."));
                    return new WorkflowExecutionResult(workflowKey, false, results);
            }

            WorkflowEdgeDefinition? nextEdge = graph.Edges.FirstOrDefault(
                e => e.SourceNodeId == currentNode.Id &&
                     e.SourcePort.Equals(sBuffyPortToFollow, StringComparison.OrdinalIgnoreCase));
            currentNode = nextEdge is not null && nodeMap.TryGetValue(nextEdge.TargetNodeId, out var nextNode)
                ? nextNode
                : null;
        }

        return new WorkflowExecutionResult(workflowKey, true, results);
    }
}
