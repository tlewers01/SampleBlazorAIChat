using Microsoft.EntityFrameworkCore;
using SampleBlazorAIChat.Data;
using SampleBlazorAIChat.Models;
using SampleBlazorAIChat.Models.Search;
using SampleBlazorAIChat.Services.Interfaces;
using SampleBlazorAIChat.Services.FileProcessing;

namespace SampleBlazorAIChat.Services;

public class ConversationManagementService : IConversationManagementService
{
    private readonly ApplicationDbContext _context;
    private readonly IFileProcessingService _fileProcessingService;
    private readonly ILogger<ConversationManagementService> _logger;

    public ConversationManagementService(
        ApplicationDbContext context,
        IFileProcessingService fileProcessingService,
        ILogger<ConversationManagementService> logger)
    {
        _context = context;
        _fileProcessingService = fileProcessingService;
        _logger = logger;
    }

    public async Task<bool> ToggleFavoriteAsync(int conversationId)
    {
        try
        {
            var conversation = await _context.Conversations.FindAsync(conversationId);
            if (conversation == null)
                return false;

            conversation.IsFavorite = !conversation.IsFavorite;
            conversation.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Toggled favorite status for conversation {ConversationId} to {IsFavorite}",
                conversationId, conversation.IsFavorite);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error toggling favorite status for conversation {ConversationId}", conversationId);
            return false;
        }
    }

    public async Task<bool> ArchiveConversationAsync(int conversationId)
    {
        try
        {
            var conversation = await _context.Conversations.FindAsync(conversationId);
            if (conversation == null)
                return false;

            conversation.IsArchived = true;
            conversation.ArchivedAt = DateTime.UtcNow;
            conversation.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Archived conversation {ConversationId}", conversationId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error archiving conversation {ConversationId}", conversationId);
            return false;
        }
    }

    public async Task<bool> UnarchiveConversationAsync(int conversationId)
    {
        try
        {
            var conversation = await _context.Conversations.FindAsync(conversationId);
            if (conversation == null)
                return false;

            conversation.IsArchived = false;
            conversation.ArchivedAt = null;
            conversation.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Unarchived conversation {ConversationId}", conversationId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error unarchiving conversation {ConversationId}", conversationId);
            return false;
        }
    }

    public async Task<bool> UpdateConversationTitleAsync(int conversationId, string newTitle)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(newTitle))
                return false;

            var conversation = await _context.Conversations.FindAsync(conversationId);
            if (conversation == null)
                return false;

            conversation.Title = newTitle.Trim();
            conversation.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Updated title for conversation {ConversationId} to '{NewTitle}'",
                conversationId, newTitle);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating title for conversation {ConversationId}", conversationId);
            return false;
        }
    }

    public async Task<bool> DeleteConversationAsync(int conversationId)
    {
        try
        {
            var conversation = await _context.Conversations
                .Include(c => c.Messages)
                .Include(c => c.Files)
                .FirstOrDefaultAsync(c => c.Id == conversationId);

            if (conversation == null)
                return false;

            // Delete associated files from storage if needed
            foreach (var file in conversation.Files)
            {
                // Note: Add file deletion logic here if storing files on disk
            }

            _context.Conversations.Remove(conversation);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Deleted conversation {ConversationId}", conversationId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting conversation {ConversationId}", conversationId);
            return false;
        }
    }

    public async Task<bool> DuplicateConversationAsync(int conversationId)
    {
        try
        {
            var originalConversation = await _context.Conversations
                .Include(c => c.Messages.OrderBy(m => m.CreatedAt))
                .Include(c => c.Files)
                .FirstOrDefaultAsync(c => c.Id == conversationId);

            if (originalConversation == null)
                return false;

            var duplicatedConversation = new Models.Conversation
            {
                Title = $"{originalConversation.Title} (Copy)",
                ModelUsed = originalConversation.ModelUsed,
                SystemPrompt = originalConversation.SystemPrompt,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IsFavorite = false, // Reset favorite status
                IsArchived = false, // Reset archived status
                ArchivedAt = null
            };

            _context.Conversations.Add(duplicatedConversation);
            await _context.SaveChangesAsync(); // Save to get ID

            // Duplicate messages
            foreach (var originalMessage in originalConversation.Messages)
            {
                var duplicatedMessage = new Models.Message
                {
                    ConversationId = duplicatedConversation.Id,
                    Role = originalMessage.Role,
                    Content = originalMessage.Content,
                    Model = originalMessage.Model,
                    TokenCount = originalMessage.TokenCount,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Messages.Add(duplicatedMessage);
            }

            // Note: Files are not duplicated to avoid storage issues
            // Users would need to re-upload files if needed

            await _context.SaveChangesAsync();

            _logger.LogInformation("Duplicated conversation {ConversationId} to new conversation {NewConversationId}",
                conversationId, duplicatedConversation.Id);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error duplicating conversation {ConversationId}", conversationId);
            return false;
        }
    }

    public async Task<int> BulkDeleteAsync(List<int> conversationIds)
    {
        if (!conversationIds.Any())
            return 0;

        try
        {
            var conversations = await _context.Conversations
                .Where(c => conversationIds.Contains(c.Id))
                .ToListAsync();

            // Clean up associated files
            foreach (var conversation in conversations)
            {
                var files = await _fileProcessingService.GetFilesForConversationAsync(conversation.Id);
                foreach (var file in files)
                {
                    await _fileProcessingService.DeleteFileAsync(file.Id);
                }
            }

            _context.Conversations.RemoveRange(conversations);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Bulk deleted {Count} conversations", conversations.Count);
            return conversations.Count;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error performing bulk delete of conversations");
            return 0;
        }
    }

    public async Task<int> BulkArchiveAsync(List<int> conversationIds)
    {
        if (!conversationIds.Any())
            return 0;

        try
        {
            var conversations = await _context.Conversations
                .Where(c => conversationIds.Contains(c.Id) && !c.IsArchived)
                .ToListAsync();

            var archiveTime = DateTime.UtcNow;
            foreach (var conversation in conversations)
            {
                conversation.IsArchived = true;
                conversation.ArchivedAt = archiveTime;
                conversation.UpdatedAt = archiveTime;
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("Bulk archived {Count} conversations", conversations.Count);
            return conversations.Count;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error performing bulk archive of conversations");
            return 0;
        }
    }

    public async Task<int> BulkUnarchiveAsync(List<int> conversationIds)
    {
        if (!conversationIds.Any())
            return 0;

        try
        {
            var conversations = await _context.Conversations
                .Where(c => conversationIds.Contains(c.Id) && c.IsArchived)
                .ToListAsync();

            foreach (var conversation in conversations)
            {
                conversation.IsArchived = false;
                conversation.ArchivedAt = null;
                conversation.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("Bulk unarchived {Count} conversations", conversations.Count);
            return conversations.Count;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error performing bulk unarchive of conversations");
            return 0;
        }
    }

    public async Task<ConversationStatistics> GetConversationStatisticsAsync(int conversationId)
    {
        try
        {
            var conversation = await _context.Conversations
                .Include(c => c.Messages)
                .Include(c => c.Files)
                .FirstOrDefaultAsync(c => c.Id == conversationId);

            if (conversation == null)
                return new ConversationStatistics();

            return new ConversationStatistics
            {
                ConversationId = conversationId,
                MessageCount = conversation.Messages.Count,
                UserMessageCount = conversation.Messages.Count(m => m.Role == "user"),
                AssistantMessageCount = conversation.Messages.Count(m => m.Role == "assistant"),
                FileCount = conversation.Files.Count,
                TotalTokens = conversation.Messages.Sum(m => m.TokenCount),
                CreatedAt = conversation.CreatedAt,
                UpdatedAt = conversation.UpdatedAt,
                ModelUsed = conversation.ModelUsed,
                HasSystemPrompt = !string.IsNullOrEmpty(conversation.SystemPrompt),
                IsFavorite = conversation.IsFavorite,
                IsArchived = conversation.IsArchived
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting statistics for conversation {ConversationId}", conversationId);
            return new ConversationStatistics();
        }
    }

    public async Task<List<Conversation>> GetSimilarConversationsAsync(int conversationId, int limit = 5)
    {
        try
        {
            var targetConversation = await _context.Conversations
                .Include(c => c.Messages)
                .FirstOrDefaultAsync(c => c.Id == conversationId);

            if (targetConversation == null)
                return new List<Conversation>();

            // Simple similarity based on model used and recent conversations
            return await _context.Conversations
                .Include(c => c.Messages)
                .Where(c => c.Id != conversationId &&
                           c.ModelUsed == targetConversation.ModelUsed)
                .OrderByDescending(c => c.UpdatedAt)
                .Take(limit)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error finding similar conversations for {ConversationId}", conversationId);
            return new List<Conversation>();
        }
    }

    public async Task CleanupEmptyConversationsAsync()
    {
        try
        {
            var emptyConversations = await _context.Conversations
                .Where(c => !c.Messages.Any())
                .Where(c => c.CreatedAt < DateTime.UtcNow.AddHours(-1)) // Only cleanup conversations older than 1 hour
                .ToListAsync();

            if (emptyConversations.Any())
            {
                _context.Conversations.RemoveRange(emptyConversations);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Cleaned up {Count} empty conversations", emptyConversations.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cleaning up empty conversations");
        }
    }
}