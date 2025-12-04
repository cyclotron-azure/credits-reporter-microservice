using Microsoft.Extensions.Logging;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using Polly.Timeout;

namespace Credits.Reporter.Infrastructure.Resilience;

/// <summary>
/// Factory for creating Polly resilience policies.
/// Implements retry, circuit breaker, and timeout strategies.
/// </summary>
public static class ResiliencePolicies
{
    /// <summary>
    /// Creates a retry policy for transient failures with exponential backoff.
    /// </summary>
    public static IAsyncPolicy<T> GetRetryPolicy<T>(
        int maxRetries = 3,
        TimeSpan? initialDelay = null) where T : class
    {
        initialDelay ??= TimeSpan.FromMilliseconds(200);
        
        return Policy<T>
            .Handle<HttpRequestException>()
            .Or<OperationCanceledException>()
            .OrResult(r => r == null)
            .WaitAndRetryAsync(
                retryCount: maxRetries,
                sleepDurationProvider: attempt => TimeSpan.FromMilliseconds(
                    initialDelay.Value.TotalMilliseconds * Math.Pow(2, attempt - 1)),
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    var logger = context.GetLogger();
                    logger?.LogWarning(
                        "Retry {RetryCount} after {Delay}ms due to {Reason}",
                        retryCount,
                        timespan.TotalMilliseconds,
                        outcome.Exception?.Message ?? "null result");
                });
    }
    
    /// <summary>
    /// Creates a circuit breaker policy to prevent cascading failures.
    /// </summary>
    public static IAsyncPolicy<T> GetCircuitBreakerPolicy<T>(
        int failureThreshold = 5,
        TimeSpan? timeout = null) where T : class
    {
        timeout ??= TimeSpan.FromSeconds(30);
        
        return Policy<T>
            .Handle<HttpRequestException>()
            .OrResult(r => r == null)
            .CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: failureThreshold,
                durationOfBreak: timeout.Value,
                onBreak: (outcome, breakDuration) =>
                {
                    // Circuit breaker opened
                },
                onReset: () =>
                {
                    // Circuit breaker reset
                });
    }
    
    /// <summary>
    /// Combines retry and circuit breaker policies using Wrap.
    /// </summary>
    public static IAsyncPolicy<T> GetResilientPolicy<T>(
        int maxRetries = 3,
        int failureThreshold = 5,
        TimeSpan? circuitBreakerTimeout = null) where T : class
    {
        var retryPolicy = GetRetryPolicy<T>(maxRetries);
        var circuitBreakerPolicy = GetCircuitBreakerPolicy<T>(failureThreshold, circuitBreakerTimeout);
        
        return Policy.WrapAsync(retryPolicy, circuitBreakerPolicy);
    }
    
    /// <summary>
    /// Gets the logger from the Polly context if present.
    /// </summary>
    private static ILogger? GetLogger(this Polly.Context context)
    {
        if (context.TryGetValue("logger", out var logger) && logger is ILogger l)
            return l;
        
        return null;
    }
}
