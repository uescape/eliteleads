using Anthropic;
using Anthropic.Models.Messages;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace EliteLeads.Application.Services;

public class ClaudeApiClientService : IClaudeApiClientService
{
    private readonly IAnthropicClient _client;
    private readonly ClaudeApiSettings _settings;
    private readonly ILogger<ClaudeApiClientService> _logger;

    public ClaudeApiClientService(
        ClaudeApiSettings settings,
        ILogger<ClaudeApiClientService> logger)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        if (string.IsNullOrWhiteSpace(settings.ApiKey))
            throw new InvalidOperationException("Claude API key is not configured.");

        _client = new AnthropicClient().WithOptions(opts =>
        {
            opts.ApiKey = settings.ApiKey;
            return opts;
        });
    }

    public async Task<T> ExecuteAsync<T>(
        string userPrompt,
        string? systemPrompt = null,
        int? maxTokens = null) where T : class
    {
        if (string.IsNullOrWhiteSpace(userPrompt))
            throw new ArgumentException("User prompt cannot be empty.", nameof(userPrompt));

        var effectiveMaxTokens = maxTokens ?? _settings.MaxTokensPerRequest;

        _logger.LogInformation(
            "Starting Claude API call: Model={Model}, MaxTokens={MaxTokens}",
            _settings.Model,
            effectiveMaxTokens);

        var retryCount = 0;
        var maxRetries = _settings.MaxRetriesPerRequest;

        while (retryCount <= maxRetries)
        {
            try
            {
                var messageCreateParams = new MessageCreateParams
                {
                    Model = _settings.Model,
                    MaxTokens = effectiveMaxTokens,
                    Messages = new List<MessageParam>
                    {
                        new MessageParam { Role = Role.User, Content = userPrompt }
                    },
                    System = string.IsNullOrEmpty(systemPrompt) ? null : systemPrompt!
                };

                var response = await _client.Messages.Create(messageCreateParams);

                LogTokenUsage(response);

                // Extract text content from response
                TextBlock? textContent = null;
                foreach (var contentBlock in response.Content)
                {
                    if (contentBlock.TryPickText(out var textBlock))
                    {
                        textContent = textBlock;
                        break;
                    }
                }

                if (textContent == null)
                    throw new InvalidOperationException("No text content in Claude response.");

                // Deserialize JSON response to type T
                try
                {
                    var result = JsonConvert.DeserializeObject<T>(textContent.Text);
                    if (result == null)
                        throw new InvalidOperationException("Deserialization resulted in null value.");

                    _logger.LogInformation(
                        "Claude API call succeeded: Model={Model}, InputTokens={InputTokens}, OutputTokens={OutputTokens}, CachedTokens={CachedTokens}",
                        _settings.Model,
                        response.Usage.InputTokens,
                        response.Usage.OutputTokens,
                        response.Usage.CacheCreationInputTokens ?? 0);

                    return result;
                }
                catch (JsonException ex)
                {
                    _logger.LogError(ex, "Failed to parse Claude response as JSON. Response text: {ResponseText}", textContent.Text);
                    throw new InvalidOperationException("Failed to parse Claude API response as JSON.", ex);
                }
            }
            catch (HttpRequestException ex) when (IsTransientFailure(ex))
            {
                retryCount++;
                if (retryCount > maxRetries)
                {
                    _logger.LogError(
                        ex,
                        "Claude API call failed after {RetryCount} retries. Final error: {ErrorMessage}",
                        retryCount,
                        ex.Message);
                    throw;
                }

                var backoffMs = (int)Math.Pow(2, retryCount - 1) * 1000; // Exponential backoff: 1s, 2s, 4s
                _logger.LogWarning(
                    "Claude API call failed (attempt {AttemptNumber}). Retrying in {BackoffMs}ms. Error: {ErrorMessage}",
                    retryCount,
                    backoffMs,
                    ex.Message);

                await Task.Delay(backoffMs);
            }
        }

        // This should not be reached, but for safety
        throw new InvalidOperationException("Claude API call exhausted all retries.");
    }

    public async Task<string> ExecuteRawAsync(
        string userPrompt,
        string? systemPrompt = null)
    {
        if (string.IsNullOrWhiteSpace(userPrompt))
            throw new ArgumentException("User prompt cannot be empty.", nameof(userPrompt));

        _logger.LogInformation(
            "Starting raw Claude API call: Model={Model}, MaxTokens={MaxTokens}",
            _settings.Model,
            _settings.MaxTokensPerRequest);

        var retryCount = 0;
        var maxRetries = _settings.MaxRetriesPerRequest;

        while (retryCount <= maxRetries)
        {
            try
            {
                var messageCreateParams = new MessageCreateParams
                {
                    Model = _settings.Model,
                    MaxTokens = _settings.MaxTokensPerRequest,
                    Messages = new List<MessageParam>
                    {
                        new MessageParam { Role = Role.User, Content = userPrompt }
                    },
                    System = string.IsNullOrEmpty(systemPrompt) ? null : systemPrompt!
                };

                var response = await _client.Messages.Create(messageCreateParams);

                LogTokenUsage(response);

                // Extract text content from response
                TextBlock? textContent = null;
                foreach (var contentBlock in response.Content)
                {
                    if (contentBlock.TryPickText(out var textBlock))
                    {
                        textContent = textBlock;
                        break;
                    }
                }

                if (textContent == null)
                    throw new InvalidOperationException("No text content in Claude response.");

                _logger.LogInformation(
                    "Raw Claude API call succeeded: Model={Model}, InputTokens={InputTokens}, OutputTokens={OutputTokens}, CachedTokens={CachedTokens}",
                    _settings.Model,
                    response.Usage.InputTokens,
                    response.Usage.OutputTokens,
                    response.Usage.CacheCreationInputTokens ?? 0);

                return textContent.Text;
            }
            catch (HttpRequestException ex) when (IsTransientFailure(ex))
            {
                retryCount++;
                if (retryCount > maxRetries)
                {
                    _logger.LogError(
                        ex,
                        "Raw Claude API call failed after {RetryCount} retries. Final error: {ErrorMessage}",
                        retryCount,
                        ex.Message);
                    throw;
                }

                var backoffMs = (int)Math.Pow(2, retryCount - 1) * 1000; // Exponential backoff: 1s, 2s, 4s
                _logger.LogWarning(
                    "Raw Claude API call failed (attempt {AttemptNumber}). Retrying in {BackoffMs}ms. Error: {ErrorMessage}",
                    retryCount,
                    backoffMs,
                    ex.Message);

                await Task.Delay(backoffMs);
            }
        }

        // This should not be reached, but for safety
        throw new InvalidOperationException("Raw Claude API call exhausted all retries.");
    }

    /// <summary>
    /// Logs detailed token usage information from the API response.
    /// </summary>
    private void LogTokenUsage(Anthropic.Models.Messages.Message response)
    {
        var cachedTokens = response.Usage.CacheCreationInputTokens ?? 0;

        _logger.LogDebug(
            "Token usage: InputTokens={InputTokens}, OutputTokens={OutputTokens}, CacheCreationInputTokens={CacheCreationInputTokens}, CacheReadInputTokens={CacheReadInputTokens}",
            response.Usage.InputTokens,
            response.Usage.OutputTokens,
            cachedTokens,
            response.Usage.CacheReadInputTokens ?? 0);
    }

    /// <summary>
    /// Determines if an HTTP request exception is transient and can be retried.
    /// </summary>
    private static bool IsTransientFailure(HttpRequestException ex)
    {
        // Treat connection timeouts and specific HTTP status codes as transient
        if (ex.InnerException is TimeoutException)
            return true;

        // Check for transient status codes (typically 408, 429, 503, 504)
        var statusCode = ex.StatusCode;
        return statusCode switch
        {
            System.Net.HttpStatusCode.RequestTimeout => true,           // 408
            System.Net.HttpStatusCode.TooManyRequests => true,          // 429
            System.Net.HttpStatusCode.ServiceUnavailable => true,       // 503
            System.Net.HttpStatusCode.GatewayTimeout => true,           // 504
            _ => false
        };
    }
}
