using Microsoft.EntityFrameworkCore;
using SampleBlazorAIChat.Data;
using SampleBlazorAIChat.Models;
using SampleBlazorAIChat.Services.Interfaces;
using System.Text;
using System.Text.Json;

namespace SampleBlazorAIChat.Services;

public class ConversationExportService : IConversationExportService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ConversationExportService> _logger;

    public ConversationExportService(
        ApplicationDbContext context,
        ILogger<ConversationExportService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<byte[]> ExportConversationAsJsonAsync(int conversationId)
    {
        try
        {
            var export = await GetConversationExportData(conversationId);
            if (export == null)
                throw new InvalidOperationException($"Conversation {conversationId} not found");

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            var json = JsonSerializer.Serialize(export, options);
            return Encoding.UTF8.GetBytes(json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export conversation {ConversationId} as JSON", conversationId);
            throw;
        }
    }

    public async Task<byte[]> ExportConversationAsTextAsync(int conversationId)
    {
        try
        {
            var export = await GetConversationExportData(conversationId);
            if (export == null)
                throw new InvalidOperationException($"Conversation {conversationId} not found");

            var sb = new StringBuilder();

            // Header
            sb.AppendLine("=".PadRight(80, '='));
            sb.AppendLine($"CONVERSATION EXPORT: {export.Title}");
            sb.AppendLine("=".PadRight(80, '='));
            sb.AppendLine($"Created: {export.CreatedAt:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"Updated: {export.UpdatedAt:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"Model: {export.ModelUsed}");
            sb.AppendLine($"Messages: {export.Messages.Count}");
            sb.AppendLine($"Files: {export.Files.Count}");
            sb.AppendLine($"Favorite: {(export.IsFavorite ? "Yes" : "No")}");
            sb.AppendLine($"Archived: {(export.IsArchived ? "Yes" : "No")}");

            if (!string.IsNullOrEmpty(export.SystemPrompt))
            {
                sb.AppendLine();
                sb.AppendLine("SYSTEM PROMPT:");
                sb.AppendLine("-".PadRight(40, '-'));
                sb.AppendLine(export.SystemPrompt);
            }

            // Files section
            if (export.Files.Any())
            {
                sb.AppendLine();
                sb.AppendLine("ATTACHED FILES:");
                sb.AppendLine("-".PadRight(40, '-'));
                foreach (var file in export.Files)
                {
                    sb.AppendLine($"• {file.OriginalFileName} ({file.ContentType}, {FormatFileSize(file.Size)})");
                    sb.AppendLine($"  Uploaded: {file.UploadedAt:yyyy-MM-dd HH:mm:ss}");
                    if (!string.IsNullOrEmpty(file.ExtractedText))
                    {
                        sb.AppendLine($"  Content Preview: {TruncateText(file.ExtractedText, 200)}");
                    }
                }
            }

            // Messages section
            sb.AppendLine();
            sb.AppendLine("CONVERSATION MESSAGES:");
            sb.AppendLine("=".PadRight(80, '='));

            foreach (var message in export.Messages.OrderBy(m => m.CreatedAt))
            {
                sb.AppendLine();
                sb.AppendLine($"[{message.CreatedAt:yyyy-MM-dd HH:mm:ss}] {message.Role.ToUpperInvariant()}:");
                if (!string.IsNullOrEmpty(message.Model))
                {
                    sb.AppendLine($"Model: {message.Model}");
                }
                sb.AppendLine("-".PadRight(40, '-'));
                sb.AppendLine(message.Content);
                sb.AppendLine($"(Tokens: {message.TokenCount})");
            }

            return Encoding.UTF8.GetBytes(sb.ToString());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export conversation {ConversationId} as text", conversationId);
            throw;
        }
    }

    public async Task<byte[]> ExportConversationAsMarkdownAsync(int conversationId)
    {
        try
        {
            var export = await GetConversationExportData(conversationId);
            if (export == null)
                throw new InvalidOperationException($"Conversation {conversationId} not found");

            var sb = new StringBuilder();

            // Header
            sb.AppendLine($"# {export.Title}");
            sb.AppendLine();
            sb.AppendLine($"**Created:** {export.CreatedAt:yyyy-MM-dd HH:mm:ss}  ");
            sb.AppendLine($"**Updated:** {export.UpdatedAt:yyyy-MM-dd HH:mm:ss}  ");
            sb.AppendLine($"**Model:** {export.ModelUsed}  ");
            sb.AppendLine($"**Messages:** {export.Messages.Count}  ");
            sb.AppendLine($"**Files:** {export.Files.Count}  ");
            sb.AppendLine($"**Favorite:** {(export.IsFavorite ? "Yes" : "No")}  ");
            sb.AppendLine($"**Archived:** {(export.IsArchived ? "Yes" : "No")}  ");

            if (!string.IsNullOrEmpty(export.SystemPrompt))
            {
                sb.AppendLine();
                sb.AppendLine("## System Prompt");
                sb.AppendLine();
                sb.AppendLine("```");
                sb.AppendLine(export.SystemPrompt);
                sb.AppendLine("```");
            }

            // Files section
            if (export.Files.Any())
            {
                sb.AppendLine();
                sb.AppendLine("## Attached Files");
                sb.AppendLine();
                foreach (var file in export.Files)
                {
                    sb.AppendLine($"- **{file.OriginalFileName}** ({file.ContentType}, {FormatFileSize(file.Size)})");
                    sb.AppendLine($"  - Uploaded: {file.UploadedAt:yyyy-MM-dd HH:mm:ss}");
                    if (!string.IsNullOrEmpty(file.ExtractedText))
                    {
                        sb.AppendLine($"  - Content Preview: {TruncateText(file.ExtractedText, 200)}");
                    }
                }
            }

            // Messages section
            sb.AppendLine();
            sb.AppendLine("## Conversation");
            sb.AppendLine();

            foreach (var message in export.Messages.OrderBy(m => m.CreatedAt))
            {
                var roleIcon = message.Role.ToLowerInvariant() switch
                {
                    "user" => "👤",
                    "assistant" => "🤖",
                    "system" => "⚙️",
                    _ => "💬"
                };

                sb.AppendLine($"### {roleIcon} {message.Role.ToUpperInvariant()}");
                sb.AppendLine();
                sb.AppendLine($"*{message.CreatedAt:yyyy-MM-dd HH:mm:ss}*");
                if (!string.IsNullOrEmpty(message.Model))
                {
                    sb.AppendLine($"*Model: {message.Model}*");
                }
                sb.AppendLine();
                sb.AppendLine(message.Content);
                sb.AppendLine();
                sb.AppendLine($"*Tokens: {message.TokenCount}*");
                sb.AppendLine();
                sb.AppendLine("---");
                sb.AppendLine();
            }

            return Encoding.UTF8.GetBytes(sb.ToString());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export conversation {ConversationId} as markdown", conversationId);
            throw;
        }
    }

    public async Task<byte[]> ExportMultipleConversationsAsync(List<int> conversationIds, ExportFormat format)
    {
        try
        {
            var exports = new List<ConversationExport>();

            foreach (var id in conversationIds)
            {
                var export = await GetConversationExportData(id);
                if (export != null)
                {
                    exports.Add(export);
                }
            }

            if (!exports.Any())
                throw new InvalidOperationException("No conversations found to export");

            return format switch
            {
                ExportFormat.Json => await ExportMultipleAsJson(exports),
                ExportFormat.Text => await ExportMultipleAsText(exports),
                ExportFormat.Markdown => await ExportMultipleAsMarkdown(exports),
                _ => throw new ArgumentException($"Unsupported export format: {format}")
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export multiple conversations");
            throw;
        }
    }

    public async Task<string> GetExportFileName(int conversationId, ExportFormat format)
    {
        var conversation = await _context.Conversations.FindAsync(conversationId);
        if (conversation == null)
            return $"conversation_{conversationId}";

        var safeTitle = SanitizeFileName(conversation.Title);
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var extension = GetFileExtension(format);

        return $"{safeTitle}_{timestamp}{extension}";
    }

    public async Task<string> GetExportFileName(List<int> conversationIds, ExportFormat format)
    {
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var extension = GetFileExtension(format);
        var count = conversationIds.Count;

        return $"conversations_{count}_{timestamp}{extension}";
    }

    private async Task<ConversationExport?> GetConversationExportData(int conversationId)
    {
        var conversation = await _context.Conversations
            .Include(c => c.Messages.OrderBy(m => m.CreatedAt))
            .Include(c => c.Files)
            .FirstOrDefaultAsync(c => c.Id == conversationId);

        if (conversation == null)
            return null;

        return new ConversationExport
        {
            Id = conversation.Id,
            Title = conversation.Title,
            CreatedAt = conversation.CreatedAt,
            UpdatedAt = conversation.UpdatedAt,
            ModelUsed = conversation.ModelUsed,
            SystemPrompt = conversation.SystemPrompt,
            IsFavorite = conversation.IsFavorite,
            IsArchived = conversation.IsArchived,
            Messages = conversation.Messages.Select(m => new MessageExport
            {
                Id = m.Id,
                Role = m.Role,
                Content = m.Content,
                Model = m.Model,
                TokenCount = m.TokenCount,
                CreatedAt = m.CreatedAt
            }).ToList(),
            Files = conversation.Files.Select(f => new FileExport
            {
                Id = f.Id,
                FileName = f.FileName,
                OriginalFileName = f.OriginalFileName,
                ContentType = f.ContentType,
                Size = f.Size,
                ExtractedText = f.ExtractedText,
                UploadedAt = f.UploadedAt
            }).ToList()
        };
    }

    private async Task<byte[]> ExportMultipleAsJson(List<ConversationExport> exports)
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        var json = JsonSerializer.Serialize(exports, options);
        return Encoding.UTF8.GetBytes(json);
    }

    private async Task<byte[]> ExportMultipleAsText(List<ConversationExport> exports)
    {
        var sb = new StringBuilder();

        sb.AppendLine("=".PadRight(80, '='));
        sb.AppendLine($"MULTIPLE CONVERSATION EXPORT - {exports.Count} Conversations");
        sb.AppendLine($"Exported: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine("=".PadRight(80, '='));

        foreach (var export in exports.OrderBy(e => e.CreatedAt))
        {
            sb.AppendLine();
            sb.AppendLine("*".PadRight(80, '*'));
            sb.AppendLine($"CONVERSATION: {export.Title}");
            sb.AppendLine("*".PadRight(80, '*'));

            var singleExport = await ExportConversationAsTextAsync(export.Id);
            var text = Encoding.UTF8.GetString(singleExport);
            sb.AppendLine(text);
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private async Task<byte[]> ExportMultipleAsMarkdown(List<ConversationExport> exports)
    {
        var sb = new StringBuilder();

        sb.AppendLine($"# Conversation Export");
        sb.AppendLine();
        sb.AppendLine($"**Exported:** {DateTime.Now:yyyy-MM-dd HH:mm:ss}  ");
        sb.AppendLine($"**Conversations:** {exports.Count}  ");
        sb.AppendLine();

        foreach (var export in exports.OrderBy(e => e.CreatedAt))
        {
            var singleExport = await ExportConversationAsMarkdownAsync(export.Id);
            var markdown = Encoding.UTF8.GetString(singleExport);
            sb.AppendLine(markdown);
            sb.AppendLine();
            sb.AppendLine("---");
            sb.AppendLine();
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static string SanitizeFileName(string fileName)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = string.Join("_", fileName.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));
        return sanitized.Length > 50 ? sanitized.Substring(0, 50) : sanitized;
    }

    private static string GetFileExtension(ExportFormat format) => format switch
    {
        ExportFormat.Json => ".json",
        ExportFormat.Text => ".txt",
        ExportFormat.Markdown => ".md",
        _ => ".txt"
    };

    private static string FormatFileSize(long bytes)
    {
        string[] suffixes = { "B", "KB", "MB", "GB" };
        int suffixIndex = 0;
        double size = bytes;

        while (size >= 1024 && suffixIndex < suffixes.Length - 1)
        {
            size /= 1024;
            suffixIndex++;
        }

        return $"{size:F1} {suffixes[suffixIndex]}";
    }

    private static string TruncateText(string text, int maxLength)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
            return text;

        return text.Substring(0, maxLength) + "...";
    }
}