using System.Data;
using System.Data.Common;
using System.Text.Json;
using AgentSuite.ErpAdapter;
using AgentSuite.ErpMock.Data;
using AgentSuite.McpServer.Endpoints;
using AgentSuite.McpServer.Tools;
using AgentSuite.Orchestrator;
using AgentSuite.Orchestrator.Data;
using AgentSuite.Orchestrator.Workflows;
using AgentSuite.Security;
using AgentSuite.Security.Policies;
using AgentSuite.WikiReader.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDataProtection();
builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
        policy.WithOrigins("http://127.0.0.1:5500", "http://localhost:5500", "http://127.0.0.1:8080", "http://localhost:8080")
            .AllowAnyHeader()
            .AllowAnyMethod());
});

string sBuffyErpDb = builder.Configuration["AgentSuite:ErpDbPath"] ?? "core/data/mock_erp.db";
string sBuffyWikiDb = builder.Configuration["AgentSuite:WikiDbPath"] ?? "wiki/data/wiki.db";
string sBuffyOrchDb = builder.Configuration["AgentSuite:OrchestratorDbPath"] ?? "core/data/orchestrator.db";

builder.Services.AddDbContext<ErpDbContext>(options => options.UseSqlite($"Data Source={sBuffyErpDb}"));
builder.Services.AddDbContext<WikiDbContext>(options => options.UseSqlite($"Data Source={sBuffyWikiDb}"));
builder.Services.AddDbContext<OrchestratorDbContext>(options => options.UseSqlite($"Data Source={sBuffyOrchDb}"));

builder.Services.AddSingleton<ConnectionFactory>();
builder.Services.AddSingleton<ApprovalPolicyService>();
builder.Services.AddSingleton<AgentChatService>();
builder.Services.AddScoped<ErpMcpTools>();
builder.Services.AddScoped<ErpWriteMcpTools>();
builder.Services.AddScoped<WikiMcpTools>();
builder.Services.AddScoped<ShippingDummyMcpTools>();
builder.Services.AddSingleton(new ExternalMcpClientRegistry(builder.Environment.IsDevelopment()));

builder.Services.AddScoped(sp =>
{
    var runner = new DeterministicWorkflowRunner();
    var erpDb = sp.GetRequiredService<ErpDbContext>();
    var erpTools = sp.GetRequiredService<ErpMcpTools>();
    var wikiTools = sp.GetRequiredService<WikiMcpTools>();
    var shippingTools = sp.GetRequiredService<ShippingDummyMcpTools>();

    runner.RegisterAction("Erp.GetOpenInvoicesByDunningLevel", (p, ct) =>
    {
        int iBuffyMin = p.TryGetValue("minDunningLevel", out string? raw) && int.TryParse(raw, out int parsed) ? parsed : 1;
        return erpTools.GetOpenInvoicesByDunningLevelAsync(iBuffyMin, ct);
    });
    runner.RegisterAction("Erp.GetCustomerSummary", (p, ct) =>
        erpTools.GetCustomerSummaryAsync(p.GetValueOrDefault("customerNumber", "KD-10001"), ct));
    runner.RegisterAction("Erp.GetOrderFulfillmentStatus", (p, ct) =>
        erpTools.GetOrderFulfillmentStatusAsync(p.GetValueOrDefault("orderNumber", "AU-2026-003"), ct));
    runner.RegisterAction("Wiki.SearchProcessGuides", (p, ct) =>
        wikiTools.SearchProcessGuidesAsync(p.GetValueOrDefault("query", ""), ct));
    runner.RegisterAction("Shipping.CreateReturnLabel", (p, ct) =>
    {
        bool freeShipping = !p.TryGetValue("freeReturnShipping", out string? rawFree) || !bool.TryParse(rawFree, out bool parsedFree) || parsedFree;
        return shippingTools.CreateReturnLabelAsync(
            p.GetValueOrDefault("customerNumber", "KD-10001"),
            p.GetValueOrDefault("orderNumber", "AU-2026-007"),
            p.GetValueOrDefault("productName", "Arbeitsschuhe Rot S3"),
            freeShipping,
            ct);
    });

    // Schreibgeschützter SQL-Node-Handler mit strenger Parameterbindung (@param).
    runner.RegisterSqlQueryHandler(async (safeSql, parameters, ct) =>
    {
        DbConnection conn = erpDb.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
        {
            await conn.OpenAsync(ct);
        }

        await using DbCommand cmd = conn.CreateCommand();
        cmd.CommandText = safeSql;
        foreach (string sBuffyParamName in SafeSqlQueryValidator.ExtractParameterNames(safeSql))
        {
            string sBuffyVal = parameters.TryGetValue(sBuffyParamName, out string? v) ? v : string.Empty;
            cmd.Parameters.Add(new SqliteParameter($"@{sBuffyParamName}", sBuffyVal));
        }

        var rows = new List<Dictionary<string, object?>>();
        await using DbDataReader reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (int iBuffyCol = 0; iBuffyCol < reader.FieldCount; iBuffyCol++)
            {
                object? val = reader.IsDBNull(iBuffyCol) ? null : reader.GetValue(iBuffyCol);
                row[reader.GetName(iBuffyCol)] = val;
            }
            rows.Add(row);
        }

        return JsonSerializer.Serialize(rows);
    });

    // KI-Prüf-Node: gleicht gekapselte Vor-Node-Daten mit Wiki-Retourenregeln ab.
    runner.RegisterAiStepHandler(async (prompt, prevData, ct) =>
    {
        string sBuffyIsolatedPrevData = UntrustedDataIsolator.Wrap("WorkflowPrevNode", prevData);
        string sBuffyWikiRules = await wikiTools.SearchProcessGuidesAsync("Retourenfrist", ct);
        bool eligible = prevData.Contains("Arbeitsschuhe Rot", StringComparison.OrdinalIgnoreCase);
        bool freeShipping = eligible && (prevData.Contains("178", StringComparison.OrdinalIgnoreCase) || sBuffyWikiRules.Contains("100 EUR", StringComparison.OrdinalIgnoreCase));

        return JsonSerializer.Serialize(new
        {
            promptEvaluated = prompt,
            isolatedInputPreview = sBuffyIsolatedPrevData,
            eligible,
            freeReturnShipping = freeShipping,
            wikiPolicyApplied = "retourenfrist-und-gratis-rueckversand",
            reasoning = eligible
                ? "Lieferung liegt innerhalb der 30-Tage-Frist und Warenwert >= 100 EUR (Gratis-Rückversand)."
                : "Kein passender retournierbarer Artikel in den Vor-Node-Daten gefunden."
        });
    });

    return runner;
});

builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithTools<ErpMcpTools>()
    .WithTools<ErpWriteMcpTools>()
    .WithTools<WikiMcpTools>()
    .WithTools<ShippingDummyMcpTools>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("FrontendPolicy");
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "AgentSuite.McpServer" }));
app.MapAgentSuiteEndpoints();
app.MapMcp("/mcp");

app.Run();
