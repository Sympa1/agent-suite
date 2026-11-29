using System.ComponentModel.DataAnnotations;

namespace AgentSuite.Orchestrator.Entities;

/// <summary>
/// Speichert ein verschlüsseltes ERP-Verbindungsprofil in der Orchestrator-Konfigurationsdatenbank.
/// </summary>
public class ErpConnectionProfile
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string ProfileName { get; set; } = string.Empty;

    [Required]
    [MaxLength(32)]
    public string ProviderType { get; set; } = "MockSqlite";

    /// <summary>
    /// Ausschließlich über <c>IDataProtector</c> verschlüsselter Connection-String (niemals Klartext).
    /// </summary>
    [Required]
    public string ProtectedConnectionString { get; set; } = string.Empty;

    public bool IsDefault { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Definiert eine logische Agenten-Persona (z. B. Fibi Buchhaltung, Klaus Werner Allrounder)
/// samt rollenbasierter Tool-Whitelist.
/// </summary>
public class AgentPersona
{
    public int Id { get; set; }

    [Required]
    [MaxLength(64)]
    public string Code { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string DisplayName { get; set; } = string.Empty;

    [Required]
    [MaxLength(300)]
    public string RoleDescription { get; set; } = string.Empty;

    [Required]
    public string SystemPrompt { get; set; } = string.Empty;

    /// <summary>
    /// JSON-Array der freigegebenen Tool-Namen für das Laufzeit-Whitelisting.
    /// </summary>
    [Required]
    public string AllowedToolsJson { get; set; } = "[]";

    [Required]
    [MaxLength(64)]
    public string ModelProvider { get; set; } = "Ollama";

    [Required]
    [MaxLength(128)]
    public string ModelName { get; set; } = "qwen2.5:14b";

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Speichert einen deterministischen JSON-Workflow für reproduzierbare Geschäftsprozesse ohne dynamisches eval.
/// </summary>
public class WorkflowDefinition
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string WorkflowKey { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public string StepsJson { get; set; } = "[]";

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Deklaratives Custom-Tool-Schema für den Custom-Tool-Builder ohne dynamische Code-Ausführung.
/// </summary>
public class CustomToolDefinition
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string ToolName { get; set; } = string.Empty;

    [Required]
    [MaxLength(400)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [MaxLength(32)]
    public string TargetType { get; set; } = "ErpReadQuery";

    [Required]
    public string ConfigJson { get; set; } = "{}";

    public bool RequiresApproval { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Konfiguration eines externen Drittanbieter-MCP-Servers (unterliegt der SSRF-Validierung).
/// </summary>
public class ExternalMcpServerConfig
{
    public int Id { get; set; }

    [Required]
    [MaxLength(64)]
    public string ServerKey { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string DisplayName { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string EndpointUrl { get; set; } = string.Empty;

    [Required]
    [MaxLength(32)]
    public string TransportType { get; set; } = "StreamableHttp";

    public bool IsEnabled { get; set; }
}

/// <summary>
/// Unveränderliches Laufzeit-Sicherheitsprotokoll für Tool-Freigaben, Blockierungen und Workflows.
/// </summary>
public class SecurityAuditLog
{
    public long Id { get; set; }

    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;

    [Required]
    [MaxLength(100)]
    public string PersonaName { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string ToolName { get; set; } = string.Empty;

    public bool Allowed { get; set; }

    [Required]
    [MaxLength(1000)]
    public string Detail { get; set; } = string.Empty;
}

/// <summary>
/// Repräsentiert eine wiederverwendbare, gruppierte Node-Vorlage aus der zentralen Node-Bibliothek.
/// Warum: Ermöglicht das mehrfache Einsetzen und zentrale Administrieren von SQL-, KI- und Aktions-Nodes
/// über mehrere Workflows hinweg.
/// </summary>
public class WorkflowNodeTemplate
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string TemplateKey { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Label { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string GroupName { get; set; } = "Allgemein";

    [Required]
    [MaxLength(32)]
    public string NodeType { get; set; } = "action";

    [MaxLength(120)]
    public string? Action { get; set; }

    public string? SqlQuery { get; set; }

    public string? PromptTemplate { get; set; }

    [Required]
    public string ParametersJson { get; set; } = "{}";

    [MaxLength(300)]
    public string? ConditionContains { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
