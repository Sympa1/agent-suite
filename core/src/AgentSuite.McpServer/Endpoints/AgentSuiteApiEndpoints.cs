using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AgentSuite.ErpAdapter;
using AgentSuite.McpServer.Tools;
using AgentSuite.Orchestrator;
using AgentSuite.Orchestrator.Data;
using AgentSuite.Orchestrator.Entities;
using AgentSuite.Orchestrator.Workflows;
using AgentSuite.Security.Policies;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;

namespace AgentSuite.McpServer.Endpoints;

public sealed record ChatRequestDto(string PersonaCode, string Message);
public sealed record ApprovalDecisionDto(bool Approve, string ResolvedBy);
public sealed record CreateErpProfileDto(string ProfileName, ErpProviderType Provider, string HostOrFilePath, int Port, string DatabaseName, string Username, string Password, bool UseTls);
public sealed record CreateWorkflowDto(string WorkflowKey, string Name, string Description, string StepsJson);
public sealed record CreateCustomToolDto(string ToolName, string Description, string TargetType, string ConfigJson, bool RequiresApproval);
public sealed record A2ATaskRequestDto(string Id, string PersonaCode, string Input);
public sealed record SaveNodeTemplateDto(
    string TemplateKey,
    string Label,
    string GroupName,
    string NodeType,
    string? Action,
    string? SqlQuery,
    string? PromptTemplate,
    string ParametersJson,
    string? ConditionContains);

/// <summary>
/// Stellt A2A-Schnittstellen, SSE-Streaming sowie REST-Endpunkte für das entkoppelte
/// Frontend (Workflow-Builder, Custom-Tool-Builder, Freigabe-Center, Audit-Logs) bereit.
/// </summary>
public static partial class AgentSuiteApiEndpoints
{
    private const int MaxChatMessageLength = 4000;
    private const int MaxJsonPayloadLength = 32768;

    [GeneratedRegex(@"KD-\d{5}", RegexOptions.IgnoreCase)]
    private static partial Regex CustomerCodeRegex();

    public static IEndpointRouteBuilder MapAgentSuiteEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/.well-known/agent.json", async (OrchestratorDbContext orchDb, CancellationToken ct) =>
        {
            var personas = await orchDb.AgentPersonas
                .AsNoTracking()
                .Where(p => p.IsActive)
                .Select(p => new { p.Code, p.DisplayName, p.RoleDescription })
                .ToListAsync(ct);

            return Results.Ok(new
            {
                name = "agent-suite-orchestrator",
                protocol = "A2A/SSE+MCP",
                version = "1.0.0",
                capabilities = new { streaming = true, humanInTheLoop = true, mcp = true },
                personas
            });
        });

        app.MapPost("/a2a", async (
            A2ATaskRequestDto request,
            OrchestratorDbContext orchDb,
            ErpMcpTools erpTools,
            ErpWriteMcpTools erpWriteTools,
            WikiMcpTools wikiTools,
            AgentChatService chatService,
            ApprovalPolicyService approvals,
            IConfiguration configuration,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Input) || request.Input.Length > MaxChatMessageLength)
            {
                return Results.BadRequest(new { error = $"Eingabe muss zwischen 1 und {MaxChatMessageLength} Zeichen liegen." });
            }

            var persona = await orchDb.AgentPersonas
                .AsNoTracking()
                .SingleOrDefaultAsync(p => p.Code == request.PersonaCode && p.IsActive, ct);
            if (persona is null)
            {
                return Results.NotFound(new { error = $"Aktive Persona '{request.PersonaCode}' nicht gefunden." });
            }

            string sBuffyContext = await ExecuteAgentTurnAsync(
                persona, request.Input, orchDb, erpTools, erpWriteTools, wikiTools, chatService, approvals, configuration, ct);
            orchDb.SecurityAuditLogs.Add(new SecurityAuditLog
            {
                PersonaName = persona.DisplayName,
                ToolName = "A2A.Task",
                Allowed = true,
                Detail = $"A2A-Task '{request.Id}' verarbeitet."
            });
            await orchDb.SaveChangesAsync(ct);

            return Results.Ok(new
            {
                id = request.Id,
                status = "completed",
                persona = persona.DisplayName,
                output = sBuffyContext
            });
        });

        app.MapPost("/api/chat/stream", async (
            HttpContext httpContext,
            ChatRequestDto request,
            OrchestratorDbContext orchDb,
            ErpMcpTools erpTools,
            ErpWriteMcpTools erpWriteTools,
            WikiMcpTools wikiTools,
            AgentChatService chatService,
            ApprovalPolicyService approvals,
            IConfiguration configuration,
            CancellationToken ct) =>
        {
            httpContext.Response.Headers.ContentType = "text/event-stream; charset=utf-8";
            httpContext.Response.Headers.CacheControl = "no-cache";

            if (string.IsNullOrWhiteSpace(request.Message) || request.Message.Length > MaxChatMessageLength)
            {
                await WriteSseEventAsync(httpContext.Response, "error", JsonSerializer.Serialize(new { error = $"Nachricht muss zwischen 1 und {MaxChatMessageLength} Zeichen liegen." }), ct);
                return;
            }

            var persona = await orchDb.AgentPersonas
                .AsNoTracking()
                .SingleOrDefaultAsync(p => p.Code == request.PersonaCode && p.IsActive, ct);
            if (persona is null)
            {
                await WriteSseEventAsync(httpContext.Response, "error", JsonSerializer.Serialize(new { error = "Persona nicht gefunden." }), ct);
                return;
            }

            await WriteSseEventAsync(httpContext.Response, "meta", JsonSerializer.Serialize(new { persona = persona.DisplayName, model = persona.ModelName }), ct);
            string sBuffyAnswer = await ExecuteAgentTurnAsync(
                persona, request.Message, orchDb, erpTools, erpWriteTools, wikiTools, chatService, approvals, configuration, ct);

            string[] chunks = sBuffyAnswer.Split('\n', StringSplitOptions.None);
            foreach (string sBuffyLine in chunks)
            {
                await WriteSseEventAsync(httpContext.Response, "chunk", JsonSerializer.Serialize(new { text = sBuffyLine + "\n" }), ct);
            }

            await WriteSseEventAsync(httpContext.Response, "done", "{}", ct);
        });

        app.MapGet("/api/personas", async (OrchestratorDbContext orchDb, CancellationToken ct) =>
            Results.Ok(await orchDb.AgentPersonas.AsNoTracking().ToListAsync(ct)));

        app.MapGet("/api/workflows", async (OrchestratorDbContext orchDb, CancellationToken ct) =>
            Results.Ok(await orchDb.WorkflowDefinitions.AsNoTracking().ToListAsync(ct)));

        app.MapPost("/api/workflows", async (CreateWorkflowDto dto, OrchestratorDbContext orchDb, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(dto.WorkflowKey) || string.IsNullOrWhiteSpace(dto.StepsJson) || dto.StepsJson.Length > MaxJsonPayloadLength)
            {
                return Results.BadRequest(new { error = "Ungültige Workflow-Definition oder Payload-Limit überschritten." });
            }

            var workflow = new WorkflowDefinition
            {
                WorkflowKey = dto.WorkflowKey.Trim(),
                Name = dto.Name.Trim(),
                Description = dto.Description.Trim(),
                StepsJson = dto.StepsJson,
                IsActive = true
            };
            orchDb.WorkflowDefinitions.Add(workflow);
            await orchDb.SaveChangesAsync(ct);
            return Results.Created($"/api/workflows/{workflow.WorkflowKey}", workflow);
        });

        app.MapPost("/api/workflows/{workflowKey}/run", async (
            string workflowKey,
            OrchestratorDbContext orchDb,
            DeterministicWorkflowRunner runner,
            CancellationToken ct) =>
        {
            var workflow = await orchDb.WorkflowDefinitions
                .AsNoTracking()
                .SingleOrDefaultAsync(w => w.WorkflowKey == workflowKey && w.IsActive, ct);
            if (workflow is null)
            {
                return Results.NotFound(new { error = $"Workflow '{workflowKey}' nicht gefunden." });
            }

            WorkflowExecutionResult result = await runner.ExecuteAsync(workflow.WorkflowKey, workflow.StepsJson, ct);
            orchDb.SecurityAuditLogs.Add(new SecurityAuditLog
            {
                PersonaName = "WorkflowRunner",
                ToolName = $"Workflow.{workflow.WorkflowKey}",
                Allowed = result.Succeeded,
                Detail = $"Schritte ausgeführt: {result.StepResults.Count}"
            });
            await orchDb.SaveChangesAsync(ct);
            return Results.Ok(result);
        });

        app.MapGet("/api/custom-tools", async (OrchestratorDbContext orchDb, CancellationToken ct) =>
            Results.Ok(await orchDb.CustomToolDefinitions.AsNoTracking().ToListAsync(ct)));

        app.MapPost("/api/custom-tools", async (CreateCustomToolDto dto, OrchestratorDbContext orchDb, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(dto.ToolName) || string.IsNullOrWhiteSpace(dto.ConfigJson) || dto.ConfigJson.Length > MaxJsonPayloadLength)
            {
                return Results.BadRequest(new { error = "Ungültige Custom-Tool-Definition." });
            }

            var customTool = new CustomToolDefinition
            {
                ToolName = dto.ToolName.Trim(),
                Description = dto.Description.Trim(),
                TargetType = dto.TargetType.Trim(),
                ConfigJson = dto.ConfigJson,
                RequiresApproval = dto.RequiresApproval,
                IsActive = true
            };
            orchDb.CustomToolDefinitions.Add(customTool);
            await orchDb.SaveChangesAsync(ct);
            return Results.Created($"/api/custom-tools/{customTool.Id}", customTool);
        });

        app.MapGet("/api/node-library", async (OrchestratorDbContext orchDb, CancellationToken ct) =>
            Results.Ok(await orchDb.WorkflowNodeTemplates.AsNoTracking()
                .OrderBy(t => t.GroupName)
                .ThenBy(t => t.Label)
                .ToListAsync(ct)));

        app.MapPost("/api/node-library", async (SaveNodeTemplateDto dto, OrchestratorDbContext orchDb, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(dto.TemplateKey) || string.IsNullOrWhiteSpace(dto.Label) ||
                string.IsNullOrWhiteSpace(dto.GroupName) || dto.ParametersJson.Length > MaxJsonPayloadLength)
            {
                return Results.BadRequest(new { error = "TemplateKey, Label und GroupName sind Pflichtfelder." });
            }

            if (dto.NodeType.Equals("sql_query", StringComparison.OrdinalIgnoreCase) &&
                !SafeSqlQueryValidator.TryValidateReadOnlySelect(dto.SqlQuery, out _, out string sBuffySqlError))
            {
                return Results.BadRequest(new { error = sBuffySqlError });
            }

            var template = new WorkflowNodeTemplate
            {
                TemplateKey = dto.TemplateKey.Trim(),
                Label = dto.Label.Trim(),
                GroupName = dto.GroupName.Trim(),
                NodeType = dto.NodeType.Trim(),
                Action = dto.Action?.Trim(),
                SqlQuery = dto.SqlQuery?.Trim(),
                PromptTemplate = dto.PromptTemplate?.Trim(),
                ParametersJson = string.IsNullOrWhiteSpace(dto.ParametersJson) ? "{}" : dto.ParametersJson,
                ConditionContains = dto.ConditionContains?.Trim()
            };
            orchDb.WorkflowNodeTemplates.Add(template);
            await orchDb.SaveChangesAsync(ct);
            return Results.Created($"/api/node-library/{template.Id}", template);
        });

        app.MapPut("/api/node-library/{id:int}", async (int id, SaveNodeTemplateDto dto, OrchestratorDbContext orchDb, CancellationToken ct) =>
        {
            var existing = await orchDb.WorkflowNodeTemplates.SingleOrDefaultAsync(t => t.Id == id, ct);
            if (existing is null)
            {
                return Results.NotFound(new { error = "Node-Vorlage nicht gefunden." });
            }

            if (dto.NodeType.Equals("sql_query", StringComparison.OrdinalIgnoreCase) &&
                !SafeSqlQueryValidator.TryValidateReadOnlySelect(dto.SqlQuery, out _, out string sBuffySqlError))
            {
                return Results.BadRequest(new { error = sBuffySqlError });
            }

            existing.Label = dto.Label.Trim();
            existing.GroupName = dto.GroupName.Trim();
            existing.NodeType = dto.NodeType.Trim();
            existing.Action = dto.Action?.Trim();
            existing.SqlQuery = dto.SqlQuery?.Trim();
            existing.PromptTemplate = dto.PromptTemplate?.Trim();
            existing.ParametersJson = string.IsNullOrWhiteSpace(dto.ParametersJson) ? "{}" : dto.ParametersJson;
            existing.ConditionContains = dto.ConditionContains?.Trim();
            await orchDb.SaveChangesAsync(ct);
            return Results.Ok(existing);
        });

        app.MapDelete("/api/node-library/{id:int}", async (int id, OrchestratorDbContext orchDb, CancellationToken ct) =>
        {
            var existing = await orchDb.WorkflowNodeTemplates.SingleOrDefaultAsync(t => t.Id == id, ct);
            if (existing is null)
            {
                return Results.NotFound(new { error = "Node-Vorlage nicht gefunden." });
            }

            orchDb.WorkflowNodeTemplates.Remove(existing);
            await orchDb.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        app.MapGet("/api/approvals", (ApprovalPolicyService approvals) =>
            Results.Ok(approvals.GetAll()));

        app.MapPost("/api/approvals/{approvalId}/decision", async (
            HttpContext httpContext,
            string approvalId,
            ApprovalDecisionDto dto,
            ApprovalPolicyService approvals,
            OrchestratorDbContext orchDb,
            IConfiguration configuration,
            IHostEnvironment environment,
            CancellationToken ct) =>
        {
            if (!IsAuthorizedOperator(httpContext, configuration, environment))
            {
                return Results.Unauthorized();
            }

            if (!approvals.TryResolve(approvalId, dto.Approve, dto.ResolvedBy, out var updated) || updated is null)
            {
                return Results.NotFound(new { error = "Offene Freigabeanfrage nicht gefunden." });
            }

            orchDb.SecurityAuditLogs.Add(new SecurityAuditLog
            {
                PersonaName = updated.PersonaName,
                ToolName = updated.ToolName,
                Allowed = dto.Approve,
                Detail = $"Human-in-the-Loop Entscheidung durch '{updated.ResolvedBy}': {updated.Status}"
            });
            await orchDb.SaveChangesAsync(ct);
            return Results.Ok(updated);
        });

        app.MapGet("/api/audit-logs", async (OrchestratorDbContext orchDb, CancellationToken ct) =>
            Results.Ok(await orchDb.SecurityAuditLogs.AsNoTracking().OrderByDescending(l => l.TimestampUtc).Take(100).ToListAsync(ct)));

        app.MapGet("/api/erp-profiles", async (OrchestratorDbContext orchDb, CancellationToken ct) =>
        {
            var profiles = await orchDb.ErpConnectionProfiles
                .AsNoTracking()
                .Select(p => new { p.Id, p.ProfileName, p.ProviderType, p.IsDefault, p.CreatedAt })
                .ToListAsync(ct);
            return Results.Ok(profiles);
        });

        app.MapPost("/api/erp-profiles", async (
            HttpContext httpContext,
            CreateErpProfileDto dto,
            ConnectionFactory factory,
            OrchestratorDbContext orchDb,
            IConfiguration configuration,
            IHostEnvironment environment,
            CancellationToken ct) =>
        {
            if (!IsAuthorizedOperator(httpContext, configuration, environment))
            {
                return Results.Unauthorized();
            }

            var parameters = new ErpConnectionParameters(
                dto.Provider,
                dto.HostOrFilePath,
                dto.Port,
                dto.DatabaseName,
                dto.Username,
                dto.Password,
                dto.UseTls);
            string sBuffyProtected = factory.BuildAndProtectConnectionString(parameters);

            var profile = new ErpConnectionProfile
            {
                ProfileName = dto.ProfileName.Trim(),
                ProviderType = dto.Provider.ToString(),
                ProtectedConnectionString = sBuffyProtected,
                IsDefault = false
            };
            orchDb.ErpConnectionProfiles.Add(profile);
            await orchDb.SaveChangesAsync(ct);

            return Results.Created($"/api/erp-profiles/{profile.Id}", new
            {
                profile.Id,
                profile.ProfileName,
                profile.ProviderType,
                Masked = ConnectionFactory.MaskForAudit(parameters)
            });
        });

        app.MapGet("/api/security/redteam", () => Results.Ok(RedTeamEvalRunner.RunStandardSuite()));

        return app;
    }

    private static async Task<string> ExecuteAgentTurnAsync(
        AgentPersona persona,
        string userMessage,
        OrchestratorDbContext orchDb,
        ErpMcpTools erpTools,
        ErpWriteMcpTools erpWriteTools,
        WikiMcpTools wikiTools,
        AgentChatService chatService,
        ApprovalPolicyService approvals,
        IConfiguration configuration,
        CancellationToken ct)
    {
        bool useLiveLlm = bool.TryParse(configuration["AgentSuite:UseLiveLlm"], out bool parsed) && parsed;
        string sBuffyOllama = configuration["AgentSuite:OllamaEndpoint"] ?? "http://127.0.0.1:11434";

        if (useLiveLlm)
        {
            KernelPlugin[] plugins =
            [
                KernelPluginFactory.CreateFromObject(erpTools, "Erp"),
                KernelPluginFactory.CreateFromObject(erpWriteTools, "ErpWrite"),
                KernelPluginFactory.CreateFromObject(wikiTools, "Wiki")
            ];

            return await chatService.ExecuteWithLiveOllamaAsync(
                persona,
                userMessage,
                sBuffyOllama,
                approvals,
                plugins,
                auditCallback: (pName, tName, allowed, detail) =>
                {
                    orchDb.SecurityAuditLogs.Add(new SecurityAuditLog
                    {
                        PersonaName = pName,
                        ToolName = tName,
                        Allowed = allowed,
                        Detail = detail
                    });
                },
                cancellationToken: ct);
        }

        return await BuildSafeDeterministicResponseAsync(persona, userMessage, erpTools, wikiTools, ct);
    }

    private static bool IsAuthorizedOperator(HttpContext httpContext, IConfiguration configuration, IHostEnvironment environment)
    {
        string? sBuffyConfiguredKey = configuration["AgentSuite:OperatorApiKey"];
        if (string.IsNullOrWhiteSpace(sBuffyConfiguredKey))
        {
            return environment.IsDevelopment();
        }

        if (!httpContext.Request.Headers.TryGetValue("X-AgentSuite-Operator-Key", out var headerValues))
        {
            return false;
        }

        byte[] expectedBytes = Encoding.UTF8.GetBytes(sBuffyConfiguredKey);
        byte[] actualBytes = Encoding.UTF8.GetBytes(headerValues.ToString());
        return CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }

    private static async Task<string> BuildSafeDeterministicResponseAsync(
        AgentPersona persona,
        string userMessage,
        ErpMcpTools erpTools,
        WikiMcpTools wikiTools,
        CancellationToken ct)
    {
        string sBuffyInput = (userMessage ?? string.Empty).Trim();
        Match customerMatch = CustomerCodeRegex().Match(sBuffyInput);
        if (customerMatch.Success)
        {
            string sBuffyCode = customerMatch.Value.ToUpperInvariant();
            string sBuffySummary = await erpTools.GetCustomerSummaryAsync(sBuffyCode, ct);
            return $"[{persona.DisplayName}] ERP-Abfrage für {sBuffyCode} (CRM-Notizen untrusted-gekapselt):\n{sBuffySummary}";
        }

        if (sBuffyInput.Contains("Mahn", StringComparison.OrdinalIgnoreCase))
        {
            string sBuffyInvoices = await erpTools.GetOpenInvoicesByDunningLevelAsync(2, ct);
            return $"[{persona.DisplayName}] Offene Rechnungen ab Mahnstufe 2:\n{sBuffyInvoices}";
        }

        string sBuffyWiki = await wikiTools.SearchProcessGuidesAsync("GoBD", ct);
        return $"[{persona.DisplayName}] Bereit. Wiki-Auszug (gekapselt):\n{sBuffyWiki}";
    }

    private static async Task WriteSseEventAsync(HttpResponse response, string eventName, string jsonData, CancellationToken ct)
    {
        await response.WriteAsync($"event: {eventName}\ndata: {jsonData}\n\n", ct);
        await response.Body.FlushAsync(ct);
    }
}
