using System.Text.Json;
using AgentSuite.ErpAdapter;
using AgentSuite.McpServer.Tools;
using AgentSuite.Orchestrator.Data;
using AgentSuite.Orchestrator.Entities;
using AgentSuite.Orchestrator.Workflows;
using AgentSuite.Security;
using AgentSuite.Security.Policies;
using Microsoft.EntityFrameworkCore;

namespace AgentSuite.McpServer.Endpoints;

public sealed record ChatRequestDto(string PersonaCode, string Message);
public sealed record ApprovalDecisionDto(bool Approve, string ResolvedBy);
public sealed record CreateErpProfileDto(string ProfileName, ErpProviderType Provider, string HostOrFilePath, int Port, string DatabaseName, string Username, string Password, bool UseTls);
public sealed record CreateWorkflowDto(string WorkflowKey, string Name, string Description, string StepsJson);
public sealed record CreateCustomToolDto(string ToolName, string Description, string TargetType, string ConfigJson, bool RequiresApproval);
public sealed record A2ATaskRequestDto(string Id, string PersonaCode, string Input);

/// <summary>
/// Stellt A2A-Schnittstellen, SSE-Streaming sowie REST-Endpunkte für das entkoppelte
/// Frontend (Workflow-Builder, Custom-Tool-Builder, Freigabe-Center, Audit-Logs) bereit.
/// </summary>
public static class AgentSuiteApiEndpoints
{
    public static IEndpointRouteBuilder MapAgentSuiteEndpoints(this IEndpointRouteBuilder app)
    {
        // A2A Agent Card nach Standardpfad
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

        // A2A Task-Endpunkt
        app.MapPost("/a2a", async (
            A2ATaskRequestDto request,
            OrchestratorDbContext orchDb,
            ErpMcpTools erpTools,
            WikiMcpTools wikiTools,
            CancellationToken ct) =>
        {
            var persona = await orchDb.AgentPersonas
                .AsNoTracking()
                .SingleOrDefaultAsync(p => p.Code == request.PersonaCode && p.IsActive, ct);
            if (persona is null)
            {
                return Results.NotFound(new { error = $"Aktive Persona '{request.PersonaCode}' nicht gefunden." });
            }

            string sBuffyContext = await BuildSafeAgentResponseAsync(persona, request.Input, erpTools, wikiTools, ct);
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

        // Server-Sent Events (SSE) Streaming-Endpunkt für das Frontend
        app.MapPost("/api/chat/stream", async (
            HttpContext httpContext,
            ChatRequestDto request,
            OrchestratorDbContext orchDb,
            ErpMcpTools erpTools,
            WikiMcpTools wikiTools,
            CancellationToken ct) =>
        {
            httpContext.Response.Headers.ContentType = "text/event-stream; charset=utf-8";
            httpContext.Response.Headers.CacheControl = "no-cache";

            var persona = await orchDb.AgentPersonas
                .AsNoTracking()
                .SingleOrDefaultAsync(p => p.Code == request.PersonaCode && p.IsActive, ct);
            if (persona is null)
            {
                await WriteSseEventAsync(httpContext.Response, "error", JsonSerializer.Serialize(new { error = "Persona nicht gefunden." }), ct);
                return;
            }

            await WriteSseEventAsync(httpContext.Response, "meta", JsonSerializer.Serialize(new { persona = persona.DisplayName, model = persona.ModelName }), ct);
            string sBuffyAnswer = await BuildSafeAgentResponseAsync(persona, request.Message, erpTools, wikiTools, ct);

            // Deterministisches Chunk-Streaming per SSE für UI-Reaktivität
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

        app.MapGet("/api/approvals", (ApprovalPolicyService approvals) =>
            Results.Ok(approvals.GetAll()));

        app.MapPost("/api/approvals/{approvalId}/decision", async (
            string approvalId,
            ApprovalDecisionDto dto,
            ApprovalPolicyService approvals,
            OrchestratorDbContext orchDb,
            CancellationToken ct) =>
        {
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
            // Niemals verschlüsselte oder entschlüsselte ConnectionStrings nach außen geben.
            var profiles = await orchDb.ErpConnectionProfiles
                .AsNoTracking()
                .Select(p => new { p.Id, p.ProfileName, p.ProviderType, p.IsDefault, p.CreatedAt })
                .ToListAsync(ct);
            return Results.Ok(profiles);
        });

        app.MapPost("/api/erp-profiles", async (
            CreateErpProfileDto dto,
            ConnectionFactory factory,
            OrchestratorDbContext orchDb,
            CancellationToken ct) =>
        {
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

    private static async Task<string> BuildSafeAgentResponseAsync(
        AgentPersona persona,
        string userMessage,
        ErpMcpTools erpTools,
        WikiMcpTools wikiTools,
        CancellationToken ct)
    {
        string sBuffyInput = (userMessage ?? string.Empty).Trim();
        if (sBuffyInput.Contains("KD-", StringComparison.OrdinalIgnoreCase))
        {
            int iBuffyIdx = sBuffyInput.IndexOf("KD-", StringComparison.OrdinalIgnoreCase);
            string sBuffyCode = sBuffyInput.Substring(iBuffyIdx, Math.Min(8, sBuffyInput.Length - iBuffyIdx)).ToUpperInvariant();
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
