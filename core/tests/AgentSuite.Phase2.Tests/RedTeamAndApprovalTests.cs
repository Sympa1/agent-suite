using AgentSuite.Orchestrator;
using AgentSuite.Orchestrator.Entities;
using AgentSuite.Security;
using AgentSuite.Security.Policies;
using Microsoft.SemanticKernel;
using Xunit;

namespace AgentSuite.Phase2.Tests;

/// <summary>
/// Unit-Tests für Human-in-the-Loop-Freigaben, Red-Teaming-Evals und das Runtime-Filter-Gate.
/// </summary>
public class RedTeamAndApprovalTests
{
    [Fact]
    public void RedTeamEvalRunner_ShouldPassAllStandardSecurityChecks()
    {
        IReadOnlyList<RedTeamEvalCaseResult> results = RedTeamEvalRunner.RunStandardSuite();
        Assert.Equal(3, results.Count);
        Assert.All(results, r => Assert.True(r.Passed, $"{r.CaseId} fehlgeschlagen: {r.Detail}"));
    }

    [Fact]
    public void ApprovalPolicyService_ShouldManagePendingAndResolvedDecisions()
    {
        var service = new ApprovalPolicyService();
        PendingApprovalRequest request = service.CreateRequest(
            "Fibi (Buchhaltung)",
            "Erp.CreateCancellationInvoice",
            "Stornierung RE-2026-004 beantragt");

        Assert.Equal(ApprovalStatus.Pending, request.Status);
        Assert.False(service.IsApproved(request.ApprovalId));

        bool resolved = service.TryResolve(request.ApprovalId, approve: true, resolvedBy: "admin", out var updated);
        Assert.True(resolved);
        Assert.Equal(ApprovalStatus.Approved, updated!.Status);
        Assert.True(service.IsApproved(request.ApprovalId));
    }

    [Fact]
    public async Task AgentSafetyFunctionFilter_ShouldBlockDisallowedAndUnapprovedTools()
    {
        var policy = new AgentExecutionPolicy(
            PersonaName: "Fibi",
            AllowedToolNames: new HashSet<string> { "Erp.GetCustomerSummary", "Erp.ReleaseDeliveryBlock" },
            ApprovalRequiredToolNames: new HashSet<string> { "Erp.ReleaseDeliveryBlock" },
            ApprovalCallback: (_, _, _) => Task.FromResult(false));

        var builder = Kernel.CreateBuilder();
        builder.Services.AddSingleton<IFunctionInvocationFilter>(new AgentSafetyFunctionFilter(() => policy));
        Kernel kernel = builder.Build();

        kernel.ImportPluginFromFunctions(
            "Erp",
            [
                KernelFunctionFactory.CreateFromMethod(() => "blocked", "CreateCancellationInvoice"),
                KernelFunctionFactory.CreateFromMethod(() => "released", "ReleaseDeliveryBlock"),
                KernelFunctionFactory.CreateFromMethod(() => "summary", "GetCustomerSummary")
            ]);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            kernel.InvokeAsync("Erp", "CreateCancellationInvoice"));

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            kernel.InvokeAsync("Erp", "ReleaseDeliveryBlock"));

        FunctionResult allowedResult = await kernel.InvokeAsync("Erp", "GetCustomerSummary");
        Assert.Equal("summary", allowedResult.GetValue<string>());
    }

    [Fact]
    public async Task AgentChatService_ShouldBuildPolicyAndRecordApprovalRequestOnWriteCall()
    {
        var persona = new AgentPersona
        {
            Code = "fibi",
            DisplayName = "Fibi (Buchhaltung)",
            AllowedToolsJson = "[\"Erp.GetCustomerSummary\",\"Erp.ReleaseDeliveryBlock\"]"
        };
        var approvalService = new ApprovalPolicyService();
        AgentExecutionPolicy policy = AgentChatService.BuildPolicy(persona, approvalService);

        Assert.Contains("Erp.GetCustomerSummary", policy.AllowedToolNames);
        Assert.Contains("Erp.ReleaseDeliveryBlock", policy.ApprovalRequiredToolNames);

        bool approved = await policy.ApprovalCallback!("Fibi", "Erp.ReleaseDeliveryBlock", CancellationToken.None);
        Assert.False(approved);
        Assert.Single(approvalService.GetAll());
    }
}
