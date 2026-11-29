using System.Text.Json;
using System.Text.RegularExpressions;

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
/// Repräsentiert einen Knoten (Node) in einem n8n-artigen Workflow-Graphen inklusive
/// optionaler SQL-Abfrage (<c>sql_query</c>) oder KI-Auswertung (<c>ai_step</c>).
/// </summary>
public sealed record WorkflowNodeDefinition(
    string Id,
    string Type,
    string Label,
    string? Action = null,
    Dictionary<string, string>? Parameters = null,
    string? ConditionContains = null,
    string? SqlQuery = null,
    string? PromptTemplate = null,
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
/// Führt lineare Schrittlisten sowie n8n-artige Node-Graph-Workflows deterministisch aus
/// und reicht strukturierte Node-Ergebnisse (<c>{{prev.*}}</c>, <c>{{nodeId.*}}</c>) weiter.
/// Warum: Vermeidet unsichere Reflection sowie dynamische Code-Ausführung (<c>eval</c>) gemäß AGENTS.md.
/// </summary>
public sealed partial class DeterministicWorkflowRunner
{
    private const int MaxGraphSteps = 50;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    [GeneratedRegex(@"\{\{([A-Za-z0-9_.\-]+)\}\}")]
    private static partial Regex TemplateVariableRegex();

    private readonly Dictionary<string, Func<IReadOnlyDictionary<string, string>, CancellationToken, Task<string>>> _handlers =
        new(StringComparer.OrdinalIgnoreCase);

    private Func<string, IReadOnlyDictionary<string, string>, CancellationToken, Task<string>>? _sqlQueryHandler;
    private Func<string, string, CancellationToken, Task<string>>? _aiStepHandler;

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
    /// Registriert den Handler für validierte schreibgeschützte <c>sql_query</c>-Nodes.
    /// </summary>
    public void RegisterSqlQueryHandler(
        Func<string, IReadOnlyDictionary<string, string>, CancellationToken, Task<string>> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        _sqlQueryHandler = handler;
    }

    /// <summary>
    /// Registriert den Handler für <c>ai_step</c>-Nodes (KI-Prüfung auf Basis der Vor-Node-Daten).
    /// </summary>
    public void RegisterAiStepHandler(Func<string, string, CancellationToken, Task<string>> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        _aiStepHandler = handler;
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
        var nodeOutputs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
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
            Dictionary<string, string> resolvedParams = ResolveParameters(currentNode.Parameters, nodeOutputs, sBuffyLastOutput);

            switch (sBuffyNodeType)
            {
                case "trigger":
                    sBuffyLastOutput = resolvedParams.Count > 0
                        ? JsonSerializer.Serialize(resolvedParams)
                        : currentNode.Label;
                    nodeOutputs[currentNode.Id] = sBuffyLastOutput;
                    results.Add(new WorkflowStepResult(currentNode.Id, "Trigger", true, sBuffyLastOutput));
                    break;

                case "sql_query":
                    if (!SafeSqlQueryValidator.TryValidateReadOnlySelect(currentNode.SqlQuery, out string sBuffySafeSql, out string sBuffySqlError))
                    {
                        results.Add(new WorkflowStepResult(currentNode.Id, "SqlQuery", false, sBuffySqlError));
                        return new WorkflowExecutionResult(workflowKey, false, results);
                    }

                    if (_sqlQueryHandler is null)
                    {
                        results.Add(new WorkflowStepResult(currentNode.Id, "SqlQuery", false, "Kein SQL-Abfrage-Handler registriert."));
                        return new WorkflowExecutionResult(workflowKey, false, results);
                    }

                    sBuffyLastOutput = await _sqlQueryHandler(sBuffySafeSql, resolvedParams, cancellationToken);
                    nodeOutputs[currentNode.Id] = sBuffyLastOutput;
                    results.Add(new WorkflowStepResult(currentNode.Id, "SqlQuery", true, sBuffyLastOutput));
                    break;

                case "ai_step":
                    string sBuffyPrompt = ResolveTemplate(currentNode.PromptTemplate ?? currentNode.Label, nodeOutputs, sBuffyLastOutput);
                    if (_aiStepHandler is null)
                    {
                        results.Add(new WorkflowStepResult(currentNode.Id, "AiStep", false, "Kein KI-Auswertungs-Handler registriert."));
                        return new WorkflowExecutionResult(workflowKey, false, results);
                    }

                    sBuffyLastOutput = await _aiStepHandler(sBuffyPrompt, sBuffyLastOutput, cancellationToken);
                    nodeOutputs[currentNode.Id] = sBuffyLastOutput;
                    results.Add(new WorkflowStepResult(currentNode.Id, "AiStep", true, sBuffyLastOutput));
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

                    sBuffyLastOutput = await handler(resolvedParams, cancellationToken);
                    nodeOutputs[currentNode.Id] = sBuffyLastOutput;
                    results.Add(new WorkflowStepResult(currentNode.Id, sBuffyAction, true, sBuffyLastOutput));
                    break;

                case "condition":
                    string sBuffyNeedle = currentNode.ConditionContains ?? string.Empty;
                    bool conditionMatched = !string.IsNullOrEmpty(sBuffyNeedle)
                        && sBuffyLastOutput.Contains(sBuffyNeedle, StringComparison.OrdinalIgnoreCase);
                    sBuffyPortToFollow = conditionMatched ? "true" : "false";
                    nodeOutputs[currentNode.Id] = sBuffyPortToFollow;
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

    private static Dictionary<string, string> ResolveParameters(
        Dictionary<string, string>? rawParams,
        IReadOnlyDictionary<string, string> nodeOutputs,
        string lastOutput)
    {
        var resolved = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (rawParams is null)
        {
            return resolved;
        }

        foreach (var kvp in rawParams)
        {
            resolved[kvp.Key] = ResolveTemplate(kvp.Value, nodeOutputs, lastOutput);
        }
        return resolved;
    }

    private static string ResolveTemplate(
        string template,
        IReadOnlyDictionary<string, string> nodeOutputs,
        string lastOutput)
    {
        if (string.IsNullOrEmpty(template))
        {
            return string.Empty;
        }

        return TemplateVariableRegex().Replace(template, match =>
        {
            string sBuffyExpr = match.Groups[1].Value;
            if (sBuffyExpr.Equals("prev.output", StringComparison.OrdinalIgnoreCase))
            {
                return lastOutput;
            }

            string[] parts = sBuffyExpr.Split('.', 2);
            if (parts.Length == 2 && nodeOutputs.TryGetValue(parts[0], out string? nodeJson))
            {
                if (TryExtractJsonField(nodeJson, parts[1], out string sBuffyFieldValue))
                {
                    return sBuffyFieldValue;
                }
            }

            return match.Value;
        });
    }

    private static bool TryExtractJsonField(string rawJson, string fieldName, out string value)
    {
        value = string.Empty;
        try
        {
            using JsonDocument doc = JsonDocument.Parse(rawJson);
            JsonElement target = doc.RootElement;
            if (target.ValueKind == JsonValueKind.Array && target.GetArrayLength() > 0)
            {
                target = target[0];
            }

            if (target.ValueKind == JsonValueKind.Object)
            {
                foreach (JsonProperty prop in target.EnumerateObject())
                {
                    if (prop.Name.Equals(fieldName, StringComparison.OrdinalIgnoreCase))
                    {
                        value = prop.Value.ValueKind == JsonValueKind.String
                            ? prop.Value.GetString() ?? string.Empty
                            : prop.Value.GetRawText();
                        return true;
                    }
                }
            }
        }
        catch (JsonException)
        {
            return false;
        }

        return false;
    }
}
