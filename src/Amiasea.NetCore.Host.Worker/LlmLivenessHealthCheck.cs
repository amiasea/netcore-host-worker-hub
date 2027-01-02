using Microsoft.Extensions.AI;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;

namespace Amiasea.NetCore.Host.Worker;

public sealed record LlmLivenessProbe(string Model, string Prompt);

public sealed class LlmLivenessHealthCheck(
    IChatClient chatClient,
    LlmLivenessProbe probe,
    ILogger<LlmLivenessHealthCheck> logger) : IHealthCheck
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(Timeout);

        try
        {
            var response = await chatClient.GetResponseAsync(
                [new ChatMessage(ChatRole.User, probe.Prompt)],
                cancellationToken: cts.Token);

            var text = response.Messages.FirstOrDefault()?.Text;
            if (string.IsNullOrWhiteSpace(text))
            {
                return HealthCheckResult.Unhealthy("LLM liveness probe returned no text.");
            }

            return HealthCheckResult.Healthy($"LLM liveness probe succeeded ({text.Length} chars).");
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            return HealthCheckResult.Unhealthy(
                $"LLM liveness probe timed out after {Timeout.TotalSeconds:0}s.");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "LLM liveness probe failed.");
            return HealthCheckResult.Unhealthy("LLM liveness probe failed.", ex);
        }
    }
}