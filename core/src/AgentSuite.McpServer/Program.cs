using AgentSuite.ErpAdapter;
using AgentSuite.ErpMock.Data;
using AgentSuite.McpServer.Endpoints;
using AgentSuite.McpServer.Tools;
using AgentSuite.Orchestrator;
using AgentSuite.Orchestrator.Data;
using AgentSuite.Orchestrator.Workflows;
using AgentSuite.Security.Policies;
using AgentSuite.WikiReader.Data;
using Microsoft.AspNetCore.DataProtection;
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
builder.Services.AddSingleton(new ExternalMcpClientRegistry(builder.Environment.IsDevelopment()));

builder.Services.AddScoped(sp =>
{
    var runner = new DeterministicWorkflowRunner();
    var erpTools = sp.GetRequiredService<ErpMcpTools>();
    var wikiTools = sp.GetRequiredService<WikiMcpTools>();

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

    return runner;
});

builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithTools<ErpMcpTools>()
    .WithTools<ErpWriteMcpTools>()
    .WithTools<WikiMcpTools>();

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
