namespace EliteLeads.Application.Interfaces;

public interface IClaudeApiClientService
{
    /// <summary>
    /// Executes a Claude API call and returns the parsed response as type T.
    /// </summary>
    /// <typeparam name="T">The type to deserialize the response JSON into</typeparam>
    /// <param name="userPrompt">The user prompt to send to Claude</param>
    /// <param name="systemPrompt">Optional system prompt to guide Claude's behavior</param>
    /// <param name="maxTokens">Optional max tokens for the response (uses default if not provided)</param>
    /// <returns>Parsed response of type T</returns>
    Task<T> ExecuteAsync<T>(string userPrompt, string? systemPrompt = null, int? maxTokens = null) where T : class;

    /// <summary>
    /// Executes a Claude API call and returns the raw text response.
    /// </summary>
    /// <param name="userPrompt">The user prompt to send to Claude</param>
    /// <param name="systemPrompt">Optional system prompt to guide Claude's behavior</param>
    /// <returns>Raw text response from Claude</returns>
    Task<string> ExecuteRawAsync(string userPrompt, string? systemPrompt = null);
}
