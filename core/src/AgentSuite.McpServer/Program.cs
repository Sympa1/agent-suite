using AgentSuite.ErpMock.Data;
using AgentSuite.McpServer.Tools;
using AgentSuite.Orchestrator.Data;
using AgentSuite.WikiReader.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDataProtection();
builder.Services.AddOpenApi();

string sBuffyErpDb = builder.Configuration["AgentSuite:ErpDbPath"] ?? "core/data/mock_erp.db";
string sBuffyWikiDb = builder.Configuration["AgentSuite:WikiDbPath"] ?? "wiki/data/wiki.db";
string sBuffyOrchDb = builder.Configuration["AgentSuite:OrchestratorDbPath"] ?? "core/data/orchestrator.db";

builder.Services.AddDbContext<ErpDbContext>(options => options.UseSqlite($"Data Source={sBuffyErpDb}"));
builder.Services.AddDbContext<WikiDbContext>(options => options.UseSqlite($"Data Source={sBuffyWikiDb}"));
builder.Services.AddDbContext<OrchestratorDbContext>(options => options.UseSqlite($"Data Source={sBuffyOrchDb}"));

builder.Services.AddScoped<ErpMcpTools>();
builder.Services.AddScoped<WikiMcpTools>();
builder.Services.AddSingleton(new ExternalMcpClientRegistry(builder.Environment.IsDevelopment()));

builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithTools<ErpMcpTools>()
    .WithTools<WikiMcpTools>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "AgentSuite.McpServer" }));
app.MapMcp("/mcp");

app.Run();
