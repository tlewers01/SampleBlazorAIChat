namespace SampleBlazorAIChat.Models.FileUpload;

public class FileUploadResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public string? FileName { get; set; }
    public string? FilePath { get; set; }
    public long FileSize { get; set; }
    public string? ContentType { get; set; }
    public string? ExtractedText { get; set; }
    public int EstimatedTokens { get; set; }
}

public class FileValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
    public string? DetectedMimeType { get; set; }
    public string? SanitizedFileName { get; set; }
}

public class FileProcessingOptions
{
    public bool ExtractText { get; set; } = true;
    public bool ValidateContent { get; set; } = true;
    public int MaxExtractedLength { get; set; } = 50000;
    public bool PreserveFormatting { get; set; } = false;
}

public class TokenUsageInfo
{
    public int CurrentMessageTokens { get; set; }
    public int FileTokens { get; set; }
    public int ConversationHistoryTokens { get; set; }
    public int TotalTokens { get; set; }
    public int MaxAllowedTokens { get; set; }
    public bool IsWithinLimits { get; set; }
    public int AvailableTokens { get; set; }
}

public static class FileExtensions
{
    public static readonly Dictionary<string, string> ExtensionToMimeType = new()
    {
        { ".txt", "text/plain" },
        { ".md", "text/markdown" },
        { ".pdf", "application/pdf" },
        { ".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document" }
    };

    public static readonly Dictionary<string, string> MimeTypeToExtension = new()
    {
        { "text/plain", ".txt" },
        { "text/markdown", ".md" },
        { "application/pdf", ".pdf" },
        { "application/vnd.openxmlformats-officedocument.wordprocessingml.document", ".docx" }
    };

    public static bool IsSupported(string extension)
    {
        return ExtensionToMimeType.ContainsKey(extension.ToLowerInvariant());
    }

    public static bool IsSupportedMimeType(string mimeType)
    {
        return MimeTypeToExtension.ContainsKey(mimeType);
    }
}