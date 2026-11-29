using AgentSuite.Orchestrator.Entities;
using Microsoft.EntityFrameworkCore;

namespace AgentSuite.Orchestrator.Data;

/// <summary>
/// Entity-Framework-Core-Datenbankkontext für Datenbank 3 (`orchestrator.db`):
/// verwaltet ERP-Verbindungsprofile, Agenten-Personas, JSON-Workflows, Custom Tools,
/// externe MCP-Endpunkte und das Sicherheits-Audit-Log getrennt von ERP und Wiki.
/// </summary>
public class OrchestratorDbContext : DbContext
{
    public OrchestratorDbContext(DbContextOptions<OrchestratorDbContext> options) : base(options)
    {
    }

    public DbSet<ErpConnectionProfile> ErpConnectionProfiles => Set<ErpConnectionProfile>();
    public DbSet<AgentPersona> AgentPersonas => Set<AgentPersona>();
    public DbSet<WorkflowDefinition> WorkflowDefinitions => Set<WorkflowDefinition>();
    public DbSet<CustomToolDefinition> CustomToolDefinitions => Set<CustomToolDefinition>();
    public DbSet<ExternalMcpServerConfig> ExternalMcpServers => Set<ExternalMcpServerConfig>();
    public DbSet<SecurityAuditLog> SecurityAuditLogs => Set<SecurityAuditLog>();
    public DbSet<WorkflowNodeTemplate> WorkflowNodeTemplates => Set<WorkflowNodeTemplate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ErpConnectionProfile>(entity =>
        {
            entity.ToTable("ErpConnectionProfiles");
            entity.HasIndex(e => e.ProfileName).IsUnique();
        });

        modelBuilder.Entity<AgentPersona>(entity =>
        {
            entity.ToTable("AgentPersonas");
            entity.HasIndex(e => e.Code).IsUnique();
        });

        modelBuilder.Entity<WorkflowDefinition>(entity =>
        {
            entity.ToTable("WorkflowDefinitions");
            entity.HasIndex(e => e.WorkflowKey).IsUnique();
        });

        modelBuilder.Entity<CustomToolDefinition>(entity =>
        {
            entity.ToTable("CustomToolDefinitions");
            entity.HasIndex(e => e.ToolName).IsUnique();
        });

        modelBuilder.Entity<ExternalMcpServerConfig>(entity =>
        {
            entity.ToTable("ExternalMcpServers");
            entity.HasIndex(e => e.ServerKey).IsUnique();
        });

        modelBuilder.Entity<SecurityAuditLog>(entity =>
        {
            entity.ToTable("SecurityAuditLogs");
        });

        modelBuilder.Entity<WorkflowNodeTemplate>(entity =>
        {
            entity.ToTable("WorkflowNodeTemplates");
            entity.HasIndex(e => e.TemplateKey).IsUnique();
        });
    }
}
