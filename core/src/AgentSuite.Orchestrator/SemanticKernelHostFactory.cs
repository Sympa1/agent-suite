using AgentSuite.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using OllamaSharp;

namespace AgentSuite.Orchestrator;

/// <summary>
/// Konfiguriert den Microsoft Semantic Kernel Host mit lokaler OllamaSharp-Inferenz
/// und dem verpflichtenden <see cref="AgentSafetyFunctionFilter"/>-Türsteher.
/// </summary>
public static class SemanticKernelHostFactory
{
    public static Kernel CreateLocalOllamaKernel(
        string ollamaEndpoint,
        string modelId,
        Func<AgentExecutionPolicy> policyAccessor)
    {
        if (string.IsNullOrWhiteSpace(ollamaEndpoint) || !Uri.TryCreate(ollamaEndpoint, UriKind.Absolute, out var endpointUri))
        {
            throw new ArgumentException("Ungültiger Ollama-Endpunkt.", nameof(ollamaEndpoint));
        }

        if (string.IsNullOrWhiteSpace(modelId))
        {
            throw new ArgumentException("Modell-ID darf nicht leer sein.", nameof(modelId));
        }

        ArgumentNullException.ThrowIfNull(policyAccessor);

        IKernelBuilder builder = Kernel.CreateBuilder();
        var ollamaClient = new OllamaApiClient(endpointUri, modelId);
        builder.AddOllamaChatCompletion(ollamaClient);
        builder.Services.AddSingleton<IFunctionInvocationFilter>(new AgentSafetyFunctionFilter(policyAccessor));
        return builder.Build();
    }
}
