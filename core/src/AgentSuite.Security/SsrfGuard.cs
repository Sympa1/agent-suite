using System.Net;
using System.Net.Sockets;

namespace AgentSuite.Security;

/// <summary>
/// Verhindert Server-Side Request Forgery (SSRF) bei externen MCP-Servern und Webhook-Endpunkten.
/// Warum: Agenten oder Konfigurationsimporte dürfen niemals lokale Verwaltungsdienste,
/// Cloud-Metadaten-IPs (169.254.169.254) oder interne RFC-1918-Netze ansprechen.
/// </summary>
public static class SsrfGuard
{
    /// <summary>
    /// Prüft, ob eine URL syntaktisch gültig, auf HTTPS/HTTP beschränkt und frei von
    /// Loopback-, Link-Local- oder privaten IP-Bereichen ist.
    /// </summary>
    public static bool TryValidateExternalEndpoint(string? rawUrl, bool allowHttpForDev, out string reason)
    {
        if (string.IsNullOrWhiteSpace(rawUrl) || !Uri.TryCreate(rawUrl.Trim(), UriKind.Absolute, out var uri))
        {
            reason = "Ungültige oder leere Endpunkt-URL.";
            return false;
        }

        bool isAllowedScheme = uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
            || (allowHttpForDev && uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase));
        if (!isAllowedScheme)
        {
            reason = $"Nicht erlaubtes URI-Schema '{uri.Scheme}'.";
            return false;
        }

        string sBuffyHost = uri.DnsSafeHost.Trim().ToLowerInvariant();
        if (sBuffyHost is "localhost" or "ip6-localhost" || sBuffyHost.EndsWith(".local", StringComparison.Ordinal))
        {
            reason = $"Lokaler Hostname '{sBuffyHost}' ist durch die SSRF-Richtlinie gesperrt.";
            return false;
        }

        if (IPAddress.TryParse(sBuffyHost, out var ipAddress) && IsPrivateOrReservedIp(ipAddress))
        {
            reason = $"Private, Loopback- oder Link-Local-IP '{ipAddress}' ist durch die SSRF-Richtlinie gesperrt.";
            return false;
        }

        reason = "OK";
        return true;
    }

    /// <summary>
    /// Erweiterte SSRF-Prüfung inklusive DNS-Auflösung gegen DNS-Rebinding auf interne IPs.
    /// </summary>
    public static async Task<(bool IsValid, string Reason)> ValidateExternalEndpointWithDnsAsync(
        string? rawUrl,
        bool allowHttpForDev,
        CancellationToken cancellationToken = default)
    {
        if (!TryValidateExternalEndpoint(rawUrl, allowHttpForDev, out string sBuffyReason))
        {
            return (false, sBuffyReason);
        }

        var uri = new Uri(rawUrl!.Trim());
        if (IPAddress.TryParse(uri.DnsSafeHost, out _))
        {
            return (true, "OK");
        }

        try
        {
            IPAddress[] addresses = await Dns.GetHostAddressesAsync(uri.DnsSafeHost, cancellationToken);
            if (addresses.Length == 0)
            {
                return (false, $"Hostname '{uri.DnsSafeHost}' konnte nicht aufgelöst werden.");
            }

            foreach (IPAddress resolvedIp in addresses)
            {
                if (IsPrivateOrReservedIp(resolvedIp))
                {
                    return (false, $"DNS-Auflösung für '{uri.DnsSafeHost}' verweist auf gesperrte interne IP '{resolvedIp}'.");
                }
            }

            return (true, "OK");
        }
        catch (SocketException)
        {
            return (false, $"DNS-Auflösung für '{uri.DnsSafeHost}' fehlgeschlagen.");
        }
    }

    public static bool IsPrivateOrReservedIp(IPAddress address)
    {
        if (IPAddress.IsLoopback(address) || address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any))
        {
            return true;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        byte[] bytes = address.GetAddressBytes();
        if (address.AddressFamily == AddressFamily.InterNetwork && bytes.Length == 4)
        {
            // 10.0.0.0/8, 127.0.0.0/8, 169.254.0.0/16 (Cloud-Metadaten), 172.16.0.0/12, 192.168.0.0/16
            return bytes[0] == 10
                || bytes[0] == 127
                || (bytes[0] == 169 && bytes[1] == 254)
                || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
                || (bytes[0] == 192 && bytes[1] == 168);
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            // fc00::/7 (Unique Local) und fe80::/10 (Link-Local)
            return address.IsIPv6LinkLocal || (bytes[0] & 0xFE) == 0xFC;
        }

        return false;
    }
}
