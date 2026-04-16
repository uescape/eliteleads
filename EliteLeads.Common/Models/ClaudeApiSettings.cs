namespace EliteLeads.Common.Models;

public class ClaudeApiSettings
{
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "claude-3-5-sonnet-20241022";
    public int MaxTokensPerRequest { get; set; } = 4000;
    public int MaxRetriesPerRequest { get; set; } = 2;
    public bool PromptCachingEnabled { get; set; } = true;
}
