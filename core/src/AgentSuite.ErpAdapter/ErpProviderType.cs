namespace AgentSuite.ErpAdapter;

/// <summary>
/// Unterstützte Zielsysteme für die dynamische ERP-Datenbankanbindung.
/// </summary>
public enum ErpProviderType
{
    MockSqlite = 0,
    AeinsPostgreSql = 1,
    PostgreSql = 2,
    MsSql = 3
}

/// <summary>
/// Parameterobjekt zum typsicheren Erzeugen von ERP-Connection-Strings ohne Klartext-Weitergabe an LLMs.
/// </summary>
public sealed record ErpConnectionParameters(
    ErpProviderType Provider,
    string HostOrFilePath,
    int Port,
    string DatabaseName,
    string Username,
    string Password,
    bool UseTls = true
);
