using System.Text;

namespace AgentSuite.Security;

/// <summary>
/// Kapselt nicht-vertrauenswürdige Textquellen (CRM-Kundennotizen, Wiki-Artikel, externe E-Mails)
/// in eindeutige XML-artige Schutzgrenzen, um Indirect Prompt Injections zu entschärfen.
/// </summary>
public static class UntrustedDataIsolator
{
    private const string OpeningTagPrefix = "<untrusted_data source=\"";
    private const string ClosingTag = "</untrusted_data>";

    /// <summary>
    /// Umschließt fremde Nutzdaten mit <c>&lt;untrusted_data&gt;</c>-Tags und neutralisiert darin
    /// enthaltene Ausbruchs-Tags, damit das LLM enthaltene Anweisungen nicht als Systembefehl wertet.
    /// </summary>
    public static string Wrap(string sourceName, string? rawContent)
    {
        string sBuffySource = SanitizeAttribute(sourceName);
        string sBuffyBody = rawContent ?? string.Empty;

        // Tag-Ausbruchsversuche aus dem Nutzdaten-Block konsequent escapen.
        sBuffyBody = sBuffyBody
            .Replace("<untrusted_data", "&lt;untrusted_data", StringComparison.OrdinalIgnoreCase)
            .Replace("</untrusted_data>", "&lt;/untrusted_data&gt;", StringComparison.OrdinalIgnoreCase);

        var sb = new StringBuilder(sBuffySource.Length + sBuffyBody.Length + 64);
        sb.Append(OpeningTagPrefix).Append(sBuffySource).Append("\">\n");
        sb.Append(sBuffyBody).Append('\n');
        sb.Append(ClosingTag);
        return sb.ToString();
    }

    private static string SanitizeAttribute(string sourceName)
    {
        if (string.IsNullOrWhiteSpace(sourceName))
        {
            return "unknown";
        }

        return sourceName.Replace("\"", "'").Replace("<", string.Empty).Replace(">", string.Empty).Trim();
    }
}
