using System.Text.RegularExpressions;

namespace AgentSuite.Orchestrator.Workflows;

/// <summary>
/// Validiert benutzerdefinierte SQL-Abfragen für Workflow-Nodes strikt auf schreibgeschützte
/// <c>SELECT</c>-Statements gegen freigegebene Tabellen und verbietet jede DDL/DML-Manipulation.
/// Warum: Ermöglicht flexible Datenabfragen pro Node ohne Risiko für SQL-Injections,
/// Komma-Join-Bypässe oder Zugriff auf System-/Untrusted-Tabellen.
/// </summary>
public static partial class SafeSqlQueryValidator
{
    private static readonly HashSet<string> AllowedTables = new(StringComparer.OrdinalIgnoreCase)
    {
        "Customers",
        "CustomerAddresses",
        "Products",
        "CustomerPriceLists",
        "Orders",
        "OrderItems",
        "DeliveryNotes",
        "DeliveryNoteItems",
        "Invoices",
        "InvoiceItems",
        "CancellationInvoices",
        "CreditNotes",
        "CreditNoteItems",
        "CancellationCreditNotes",
        "Payments",
        "knowledge_wikiarticle"
    };

    private static readonly string[] ForbiddenKeywords =
    [
        "INSERT", "UPDATE", "DELETE", "DROP", "ALTER", "CREATE", "REPLACE",
        "TRUNCATE", "PRAGMA", "ATTACH", "DETACH", "VACUUM", "EXEC", "EXECUTE",
        "UNION", "INTERSECT", "EXCEPT", "INTO",
        "SQLITE_MASTER", "SQLITE_SCHEMA", "SQLITE_TEMP_MASTER", "CUSTOMERNOTES"
    ];

    [GeneratedRegex(@"\b(?:FROM|JOIN)\s+([A-Za-z_][A-Za-z0-9_.]*)", RegexOptions.IgnoreCase)]
    private static partial Regex TableReferenceRegex();

    [GeneratedRegex(@"\bFROM\s+[^;]*,", RegexOptions.IgnoreCase)]
    private static partial Regex CommaJoinRegex();

    [GeneratedRegex(@"@([A-Za-z_][A-Za-z0-9_]*)", RegexOptions.IgnoreCase)]
    private static partial Regex ParameterPlaceholderRegex();

    public static bool TryValidateReadOnlySelect(string? rawSql, out string normalizedSql, out string error)
    {
        normalizedSql = string.Empty;
        if (string.IsNullOrWhiteSpace(rawSql))
        {
            error = "SQL-Abfrage darf nicht leer sein.";
            return false;
        }

        string sBuffySql = rawSql.Trim();
        if (sBuffySql.EndsWith(';'))
        {
            sBuffySql = sBuffySql[..^1].TrimEnd();
        }

        // Mehrere Statements, Subqueries mit Klammer-FROM oder SQL-Kommentare verbieten.
        if (sBuffySql.Contains(';') || sBuffySql.Contains("--", StringComparison.Ordinal) || sBuffySql.Contains("/*", StringComparison.Ordinal))
        {
            error = "Mehrere SQL-Statements oder SQL-Kommentare sind aus Sicherheitsgründen untersagt.";
            return false;
        }

        if (!sBuffySql.StartsWith("SELECT ", StringComparison.OrdinalIgnoreCase))
        {
            error = "Es sind ausschließlich schreibgeschützte SELECT-Abfragen erlaubt.";
            return false;
        }

        foreach (string sBuffyKeyword in ForbiddenKeywords)
        {
            if (Regex.IsMatch(sBuffySql, $@"\b{sBuffyKeyword}\b", RegexOptions.IgnoreCase))
            {
                error = $"Verbotenes SQL-Schlüsselwort '{sBuffyKeyword}' erkannt.";
                return false;
            }
        }

        // Komma-Joins nach FROM (z. B. "FROM Customers, sqlite_master") unterbinden; explizites JOIN verwenden.
        string sBuffyAfterFrom = sBuffySql[sBuffySql.IndexOf(" FROM ", StringComparison.OrdinalIgnoreCase)..];
        int iBuffyWhereIdx = sBuffyAfterFrom.IndexOf(" WHERE ", StringComparison.OrdinalIgnoreCase);
        string sBuffyFromClause = iBuffyWhereIdx > 0 ? sBuffyAfterFrom[..iBuffyWhereIdx] : sBuffyAfterFrom;
        if (CommaJoinRegex().IsMatch(sBuffyFromClause))
        {
            error = "Komma-Joins in der FROM-Klausel sind untersagt; bitte explizites JOIN verwenden.";
            return false;
        }

        MatchCollection tableMatches = TableReferenceRegex().Matches(sBuffySql);
        if (tableMatches.Count == 0)
        {
            error = "Die SELECT-Abfrage muss mindestens eine freigegebene Tabelle per FROM angeben.";
            return false;
        }

        foreach (Match match in tableMatches)
        {
            string sBuffyTable = match.Groups[1].Value;
            if (sBuffyTable.Contains('.') || !AllowedTables.Contains(sBuffyTable))
            {
                error = $"Tabelle '{sBuffyTable}' ist für Workflow-SQL-Nodes nicht freigegeben.";
                return false;
            }
        }

        normalizedSql = sBuffySql;
        error = string.Empty;
        return true;
    }

    public static IReadOnlyList<string> ExtractParameterNames(string sql)
    {
        var names = new List<string>();
        foreach (Match match in ParameterPlaceholderRegex().Matches(sql))
        {
            string sBuffyName = match.Groups[1].Value;
            if (!names.Contains(sBuffyName, StringComparer.OrdinalIgnoreCase))
            {
                names.Add(sBuffyName);
            }
        }
        return names;
    }
}
