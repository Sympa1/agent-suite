using AgentSuite.ErpMock.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AgentSuite.ErpAdapter;

/// <summary>
/// Baut typsichere EF-Core-Connection-Strings für das lokale Mock-ERP sowie externe ERP-Systeme
/// (aeins, PostgreSQL, MSSQL) und schützt Zugangsdaten über <see cref="IDataProtector"/>.
/// Warum: Verbindungszeichenfolgen und Passwörter dürfen niemals im Klartext persistiert,
/// geloggt oder in den Kontext eines Sprachmodells übergeben werden.
/// </summary>
public sealed class ConnectionFactory
{
    private const string ProtectorPurpose = "AgentSuite.ErpAdapter.ConnectionStrings.v1";
    private readonly IDataProtector _protector;

    public ConnectionFactory(IDataProtectionProvider dataProtectionProvider)
    {
        ArgumentNullException.ThrowIfNull(dataProtectionProvider);
        _protector = dataProtectionProvider.CreateProtector(ProtectorPurpose);
    }

    /// <summary>
    /// Erstellt einen verschlüsselten Connection-String aus strukturierten Verbindungsparametern.
    /// </summary>
    public string BuildAndProtectConnectionString(ErpConnectionParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        string sBuffyPlain = BuildPlainConnectionString(parameters);
        return _protector.Protect(sBuffyPlain);
    }

    /// <summary>
    /// Entschlüsselt einen geschützten Connection-String ausschließlich im Speicher und erzeugt
    /// daraus konfigurierte <see cref="DbContextOptions{ErpDbContext}"/> für den EF-Core-Provider.
    /// </summary>
    public DbContextOptions<ErpDbContext> CreateErpDbContextOptions(
        ErpProviderType provider,
        string protectedConnectionString)
    {
        if (string.IsNullOrWhiteSpace(protectedConnectionString))
        {
            throw new ArgumentException("Der verschlüsselte Connection-String darf nicht leer sein.", nameof(protectedConnectionString));
        }

        string sBuffyPlain = _protector.Unprotect(protectedConnectionString);
        var builder = new DbContextOptionsBuilder<ErpDbContext>();

        switch (provider)
        {
            case ErpProviderType.MockSqlite:
                builder.UseSqlite(sBuffyPlain);
                break;
            case ErpProviderType.AeinsPostgreSql:
            case ErpProviderType.PostgreSql:
                builder.UseNpgsql(sBuffyPlain);
                break;
            case ErpProviderType.MsSql:
                builder.UseSqlServer(sBuffyPlain);
                break;
            default:
                throw new NotSupportedException($"Nicht unterstützter ERP-Provider: {provider}");
        }

        return builder.Options;
    }

    /// <summary>
    /// Erzeugt eine maskierte Kurzbeschreibung der Verbindung für UI und Audit-Logs ohne Geheimnisse.
    /// </summary>
    public static string MaskForAudit(ErpConnectionParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return parameters.Provider == ErpProviderType.MockSqlite
            ? $"Provider={parameters.Provider};DataSource={parameters.HostOrFilePath}"
            : $"Provider={parameters.Provider};Host={parameters.HostOrFilePath};Port={parameters.Port};Database={parameters.DatabaseName};User={parameters.Username};Password=***";
    }

    private static string BuildPlainConnectionString(ErpConnectionParameters parameters)
    {
        return parameters.Provider switch
        {
            ErpProviderType.MockSqlite => BuildSqliteConnectionString(parameters.HostOrFilePath),
            ErpProviderType.AeinsPostgreSql or ErpProviderType.PostgreSql => BuildPostgresConnectionString(parameters),
            ErpProviderType.MsSql => BuildMsSqlConnectionString(parameters),
            _ => throw new NotSupportedException($"Nicht unterstützter ERP-Provider: {parameters.Provider}")
        };
    }

    private static string BuildSqliteConnectionString(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Der SQLite-Dateipfad darf nicht leer sein.", nameof(filePath));
        }

        var sqliteBuilder = new SqliteConnectionStringBuilder
        {
            DataSource = filePath,
            ForeignKeys = true
        };
        return sqliteBuilder.ConnectionString;
    }

    private static string BuildPostgresConnectionString(ErpConnectionParameters parameters)
    {
        ValidateNetworkParameters(parameters);
        string sBuffySsl = parameters.UseTls ? "Require" : "Prefer";
        return $"Host={SanitizeValue(parameters.HostOrFilePath)};Port={parameters.Port};Database={SanitizeValue(parameters.DatabaseName)};Username={SanitizeValue(parameters.Username)};Password={SanitizeValue(parameters.Password)};SSL Mode={sBuffySsl};";
    }

    private static string BuildMsSqlConnectionString(ErpConnectionParameters parameters)
    {
        ValidateNetworkParameters(parameters);
        string sBuffyEncrypt = parameters.UseTls ? "True" : "False";
        return $"Server={SanitizeValue(parameters.HostOrFilePath)},{parameters.Port};Database={SanitizeValue(parameters.DatabaseName)};User Id={SanitizeValue(parameters.Username)};Password={SanitizeValue(parameters.Password)};Encrypt={sBuffyEncrypt};TrustServerCertificate=False;";
    }

    private static void ValidateNetworkParameters(ErpConnectionParameters parameters)
    {
        if (string.IsNullOrWhiteSpace(parameters.HostOrFilePath) ||
            string.IsNullOrWhiteSpace(parameters.DatabaseName) ||
            string.IsNullOrWhiteSpace(parameters.Username))
        {
            throw new ArgumentException("Host, Datenbankname und Benutzername sind für externe ERPs Pflichtfelder.");
        }

        if (parameters.Port is < 1 or > 65535)
        {
            throw new ArgumentOutOfRangeException(nameof(parameters), "Ungültiger TCP-Port.");
        }
    }

    private static string SanitizeValue(string value)
    {
        // Semikolon- und Zeilenumbruch-Injection in Connection-Strings konsequent unterbinden.
        if (value.Contains(';') || value.Contains('\r') || value.Contains('\n'))
        {
            throw new ArgumentException("Ungültige Steuerzeichen im Verbindungsparameter erkannt.");
        }

        return value.Trim();
    }
}
