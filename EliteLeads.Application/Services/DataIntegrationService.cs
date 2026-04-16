using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace EliteLeads.Application.Services;

public class DataIntegrationService : IDataIntegrationService
{
    private readonly IClaudeApiClientService _claudeApiClient;
    private readonly ITokenBudgetService _tokenBudgetService;
    private readonly ILogger<DataIntegrationService> _logger;

    // Static list of known EliteLeads Lead fields
    private static readonly List<string> EliteLeadsLeadFields = new()
    {
        "FirstName",
        "LastName",
        "Email",
        "PhoneNumber",
        "CompanyName",
        "JobTitle",
        "Source",
        "Status",
        "LeadScore",
        "Notes",
        "CreatedDate",
        "LastContactDate"
    };

    public DataIntegrationService(
        IClaudeApiClientService claudeApiClient,
        ITokenBudgetService tokenBudgetService,
        ILogger<DataIntegrationService> logger)
    {
        _claudeApiClient = claudeApiClient ?? throw new ArgumentNullException(nameof(claudeApiClient));
        _tokenBudgetService = tokenBudgetService ?? throw new ArgumentNullException(nameof(tokenBudgetService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<CsvMappingResponseDto> MapCsvHeadersAsync(
        CsvMappingRequestDto request,
        long userId,
        long? agencyId)
    {
        try
        {
            // Validate input
            if (request == null)
            {
                _logger.LogWarning("CSV mapping request is null for UserId={UserId}", userId);
                return new CsvMappingResponseDto
                {
                    Success = false,
                    ErrorMessage = "CSV mapping request is required",
                    Mappings = new()
                };
            }

            if (request.CsvHeaders == null || request.CsvHeaders.Count == 0)
            {
                _logger.LogWarning("CSV headers list is empty for UserId={UserId}", userId);
                return new CsvMappingResponseDto
                {
                    Success = false,
                    ErrorMessage = "CSV headers list cannot be empty",
                    Mappings = new()
                };
            }

            _logger.LogInformation(
                "Starting CSV header mapping: UserId={UserId}, AgencyId={AgencyId}, HeaderCount={HeaderCount}",
                userId,
                agencyId,
                request.CsvHeaders.Count);

            // Build Claude prompts
            var systemPrompt = BuildSystemPrompt();
            var userPrompt = BuildUserPrompt(request.CsvHeaders);

            // Call Claude API with max tokens for mapping response
            List<CsvMappingDto> mappings;
            int inputTokens = 0;
            int outputTokens = 0;

            try
            {
                mappings = await _claudeApiClient.ExecuteAsync<List<CsvMappingDto>>(
                    userPrompt,
                    systemPrompt,
                    maxTokens: 2000);

                // Note: We don't have direct access to token usage from ExecuteAsync<T>
                // The token logging happens inside ClaudeApiClientService
                // We'll estimate tokens based on request/response size for logging purposes
                inputTokens = EstimateTokens(systemPrompt + userPrompt);
                outputTokens = EstimateTokens(JsonConvert.SerializeObject(mappings));

                _logger.LogInformation(
                    "Claude API call succeeded: UserId={UserId}, MappingCount={MappingCount}",
                    userId,
                    mappings.Count);
            }
            catch (JsonException ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to parse Claude response as JSON for CSV mapping: UserId={UserId}",
                    userId);

                // Log failed usage
                await _tokenBudgetService.LogUsageAsync(userId, agencyId, new TokenUsageDto
                {
                    OperationType = "csv_mapping",
                    InputTokens = EstimateTokens(systemPrompt + userPrompt),
                    OutputTokens = 0,
                    CachedTokens = 0,
                    Success = false,
                    CreatedAt = DateTime.UtcNow
                });

                return new CsvMappingResponseDto
                {
                    Success = false,
                    ErrorMessage = "Failed to parse Claude API response as JSON",
                    Mappings = new()
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Claude API call failed for CSV mapping: UserId={UserId}",
                    userId);

                // Log failed usage
                await _tokenBudgetService.LogUsageAsync(userId, agencyId, new TokenUsageDto
                {
                    OperationType = "csv_mapping",
                    InputTokens = EstimateTokens(systemPrompt + userPrompt),
                    OutputTokens = 0,
                    CachedTokens = 0,
                    Success = false,
                    CreatedAt = DateTime.UtcNow
                });

                return new CsvMappingResponseDto
                {
                    Success = false,
                    ErrorMessage = $"Claude API call failed: {ex.Message}",
                    Mappings = new()
                };
            }

            // Log successful token usage
            await _tokenBudgetService.LogUsageAsync(userId, agencyId, new TokenUsageDto
            {
                OperationType = "csv_mapping",
                InputTokens = inputTokens,
                OutputTokens = outputTokens,
                CachedTokens = 0,
                Success = true,
                CreatedAt = DateTime.UtcNow
            });

            return new CsvMappingResponseDto
            {
                Success = true,
                Mappings = mappings ?? new(),
                InputTokens = inputTokens,
                OutputTokens = outputTokens,
                ErrorMessage = null
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Unexpected error in MapCsvHeadersAsync: UserId={UserId}, AgencyId={AgencyId}",
                userId,
                agencyId);

            return new CsvMappingResponseDto
            {
                Success = false,
                ErrorMessage = "An unexpected error occurred during CSV mapping",
                Mappings = new()
            };
        }
    }

    /// <summary>
    /// Builds the system prompt for Claude to act as a CSV field mapping assistant.
    /// </summary>
    private string BuildSystemPrompt()
    {
        var fieldsDescription = string.Join("\n", EliteLeadsLeadFields.Select((field, index) =>
        {
            return field switch
            {
                "FirstName" => $"- {field} (string) - Person's first name",
                "LastName" => $"- {field} (string) - Person's last name",
                "Email" => $"- {field} (email) - Person's email address",
                "PhoneNumber" => $"- {field} (phone) - Person's phone number",
                "CompanyName" => $"- {field} (string) - Company or organization name",
                "JobTitle" => $"- {field} (string) - Person's job title or position",
                "Source" => $"- {field} (string) - Where the lead came from (e.g., Website, LinkedIn, Referral)",
                "Status" => $"- {field} (enum: New, Contacted, Qualified, Disqualified, Won, Lost) - Current lead status",
                "LeadScore" => $"- {field} (number 0-100) - Quality score of the lead",
                "Notes" => $"- {field} (text) - Additional notes or comments about the lead",
                "CreatedDate" => $"- {field} (datetime) - When the lead was created",
                "LastContactDate" => $"- {field} (datetime) - When the lead was last contacted",
                _ => $"- {field}"
            };
        }));

        return $@"You are a CSV field mapping assistant. Your job is to intelligently map CSV column headers to EliteLeads Lead schema fields.

EliteLeads Lead Schema Fields:
{fieldsDescription}

For each CSV column provided, analyze the column name and suggest the best matching EliteLeads field.

Consider:
- Semantic similarity (e.g., 'email_address' maps to 'Email')
- Common naming variations (e.g., 'first_name', 'fname', 'first' all map to 'FirstName')
- Data type compatibility
- Context and business logic

Return a JSON array of mappings with this structure:
{{
  ""csvColumnName"": ""..."",
  ""eliteLeadsField"": ""..."",
  ""dataType"": ""string|email|phone|number|datetime"",
  ""confidenceScore"": 0.0
}}

IMPORTANT RULES:
- Only include mappings where confidence >= 0.5
- If a CSV column has no good match (confidence < 0.5), omit it from the response
- Return ONLY valid JSON array, no markdown, no explanation text
- All field names must be exact matches from the EliteLeads schema above
- Sort mappings by CSV column order (same order as input)";
    }

    /// <summary>
    /// Builds the user prompt containing the CSV headers to map.
    /// </summary>
    private string BuildUserPrompt(List<string> csvHeaders)
    {
        var headersList = string.Join(", ", csvHeaders);
        return $@"CSV Headers: {headersList}

Map these CSV columns to EliteLeads fields. Return JSON array only.";
    }

    /// <summary>
    /// Estimates token count for a text string (rough approximation: ~4 chars per token).
    /// Used for logging purposes when actual token counts are not available from Claude API.
    /// </summary>
    private int EstimateTokens(string text)
    {
        if (string.IsNullOrEmpty(text))
            return 0;

        // Rough estimate: ~4 characters per token on average
        return Math.Max(1, text.Length / 4);
    }
}
