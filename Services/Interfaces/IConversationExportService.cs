using SampleBlazorAIChat.Models;

namespace SampleBlazorAIChat.Services.Interfaces;

public interface IConversationExportService
{
    Task<byte[]> ExportConversationAsJsonAsync(int conversationId);
    Task<byte[]> ExportConversationAsTextAsync(int conversationId);
    Task<byte[]> ExportConversationAsMarkdownAsync(int conversationId);
    Task<byte[]> ExportMultipleConversationsAsync(List<int> conversationIds, ExportFormat format);
    Task<string> GetExportFileName(int conversationId, ExportFormat format);
    Task<string> GetExportFileName(List<int> conversationIds, ExportFormat format);
}

public enum ExportFormat
{
    Json,
    Text,
    Markdown
}

public class ConversationExport
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string ModelUsed { get; set; } = string.Empty;
    public string? SystemPrompt { get; set; }
    public bool IsFavorite { get; set; }
    public bool IsArchived { get; set; }
    public List<MessageExport> Messages { get; set; } = new();
    public List<FileExport> Files { get; set; } = new();
}

public class MessageExport
{
    public int Id { get; set; }
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? Model { get; set; }
    public int TokenCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class FileExport
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long Size { get; set; }
    public string? ExtractedText { get; set; }
    public DateTime UploadedAt { get; set; }
}