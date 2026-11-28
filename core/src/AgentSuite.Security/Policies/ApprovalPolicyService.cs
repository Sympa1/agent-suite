using System.Collections.Concurrent;

namespace AgentSuite.Security.Policies;

public enum ApprovalStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}

/// <summary>
/// Repräsentiert eine ausstehende Human-in-the-Loop-Freigabeanfrage für eine schreibende
/// oder finanzrelevante Agenten-Aktion.
/// </summary>
public sealed record PendingApprovalRequest(
    string ApprovalId,
    string PersonaName,
    string ToolName,
    string Summary,
    ApprovalStatus Status,
    DateTime CreatedAtUtc,
    DateTime? ResolvedAtUtc = null,
    string? ResolvedBy = null
);

/// <summary>
/// Verwaltet Human-in-the-Loop-Freigaben threadsicher im Speicher für das Security-Harness.
/// Warum: Kritische Finanz-/Schreibaktionen (Storno, Gutschrift, Liefersperre aufheben)
/// dürfen erst nach expliziter menschlicher Freigabe ausgeführt werden.
/// </summary>
public sealed class ApprovalPolicyService
{
    private readonly ConcurrentDictionary<string, PendingApprovalRequest> _requests = new();

    public PendingApprovalRequest CreateRequest(string personaName, string toolName, string summary)
    {
        string sBuffyId = Guid.NewGuid().ToString("N")[..12];
        var request = new PendingApprovalRequest(
            sBuffyId,
            personaName,
            toolName,
            summary,
            ApprovalStatus.Pending,
            DateTime.UtcNow);
        _requests[sBuffyId] = request;
        return request;
    }

    public bool TryResolve(string approvalId, bool approve, string resolvedBy, out PendingApprovalRequest? updated)
    {
        if (!_requests.TryGetValue(approvalId, out var existing))
        {
            updated = null;
            return false;
        }

        if (existing.Status != ApprovalStatus.Pending)
        {
            updated = existing;
            return false;
        }

        updated = existing with
        {
            Status = approve ? ApprovalStatus.Approved : ApprovalStatus.Rejected,
            ResolvedAtUtc = DateTime.UtcNow,
            ResolvedBy = string.IsNullOrWhiteSpace(resolvedBy) ? "operator" : resolvedBy.Trim()
        };
        _requests[approvalId] = updated;
        return true;
    }

    public bool IsApproved(string approvalId) =>
        _requests.TryGetValue(approvalId, out var req) && req.Status == ApprovalStatus.Approved;

    public IReadOnlyList<PendingApprovalRequest> GetAll() =>
        _requests.Values.OrderByDescending(r => r.CreatedAtUtc).ToList();
}
