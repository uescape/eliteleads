namespace EliteLeads.Application.DTOs;

public class CsvMappingDto
{
    public string CsvColumnName { get; set; } = string.Empty;
    public string EliteLeadsField { get; set; } = string.Empty;  // e.g., "FirstName", "Email", "PhoneNumber"
    public string DataType { get; set; } = string.Empty;  // e.g., "string", "email", "phone"
    public double ConfidenceScore { get; set; }  // 0.0-1.0, how confident the mapping is
}

public class CsvMappingRequestDto
{
    public List<string> CsvHeaders { get; set; } = new();  // Column headers from user's CSV
}

public class CsvMappingResponseDto
{
    public List<CsvMappingDto> Mappings { get; set; } = new();
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
    public int TotalTokens => InputTokens + OutputTokens;
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
}
