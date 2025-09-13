using Microsoft.EntityFrameworkCore;
using SampleBlazorAIChat.Data;
using SampleBlazorAIChat.Models.Analytics;
using SampleBlazorAIChat.Services.Interfaces;

namespace SampleBlazorAIChat.Services;

public class AnalyticsService : IAnalyticsService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AnalyticsService> _logger;

    public AnalyticsService(
        ApplicationDbContext context,
        ILogger<AnalyticsService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<AnalyticsData> GetAnalyticsDataAsync()
    {
        try
        {
            _logger.LogInformation("Generating analytics data");

            var analytics = new AnalyticsData
            {
                TotalConversations = await _context.Conversations.CountAsync(),
                TotalMessages = await _context.Messages.CountAsync(),
                TotalTokens = await _context.Messages.SumAsync(m => (long)m.TokenCount),
                TotalFiles = await _context.Files.CountAsync(),
                ConversationsTimeline = await GetConversationsTimelineAsync(),
                ModelUsage = await GetModelUsageAsync(),
                TopConversationsByMessages = await GetTopConversationsByMessagesAsync(),
                FileTypeDistribution = await GetFileTypeDistributionAsync(),
                RecentActivity = await GetRecentActivityAsync()
            };

            _logger.LogInformation("Analytics data generated successfully");
            return analytics;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate analytics data");
            throw;
        }
    }

    public async Task<List<ConversationTimelinePoint>> GetConversationsTimelineAsync(int days = 30)
    {
        try
        {
            var startDate = DateTime.UtcNow.AddDays(-days).Date;

            var timeline = await _context.Conversations
                .Where(c => c.CreatedAt >= startDate)
                .GroupBy(c => c.CreatedAt.Date)
                .Select(g => new ConversationTimelinePoint
                {
                    Date = g.Key,
                    Count = g.Count()
                })
                .OrderBy(t => t.Date)
                .ToListAsync();

            // Fill in missing dates with zero counts
            var result = new List<ConversationTimelinePoint>();
            var currentDate = startDate;

            while (currentDate <= DateTime.UtcNow.Date)
            {
                var existingPoint = timeline.FirstOrDefault(t => t.Date == currentDate);
                result.Add(existingPoint ?? new ConversationTimelinePoint
                {
                    Date = currentDate,
                    Count = 0
                });
                currentDate = currentDate.AddDays(1);
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get conversations timeline");
            throw;
        }
    }

    public async Task<List<ModelUsageData>> GetModelUsageAsync()
    {
        try
        {
            var modelUsage = await _context.Messages
                .Where(m => !string.IsNullOrEmpty(m.Model))
                .GroupBy(m => m.Model!)
                .Select(g => new ModelUsageData
                {
                    Model = g.Key,
                    Count = g.Count(),
                    TotalTokens = g.Sum(m => (long)m.TokenCount)
                })
                .OrderByDescending(m => m.Count)
                .ToListAsync();

            // Also check conversation-level model usage for conversations without message-level models
            var conversationModels = await _context.Conversations
                .Where(c => !string.IsNullOrEmpty(c.ModelUsed) &&
                           !_context.Messages.Any(m => m.ConversationId == c.Id && !string.IsNullOrEmpty(m.Model)))
                .GroupBy(c => c.ModelUsed!)
                .Select(g => new
                {
                    Model = g.Key,
                    Count = g.Sum(c => c.Messages.Count),
                    TotalTokens = g.Sum(c => c.Messages.Sum(m => (long)m.TokenCount))
                })
                .ToListAsync();

            // Merge conversation-level model data
            foreach (var cm in conversationModels)
            {
                var existing = modelUsage.FirstOrDefault(m => m.Model == cm.Model);
                if (existing != null)
                {
                    existing.Count += cm.Count;
                    existing.TotalTokens += cm.TotalTokens;
                }
                else
                {
                    modelUsage.Add(new ModelUsageData
                    {
                        Model = cm.Model,
                        Count = cm.Count,
                        TotalTokens = cm.TotalTokens
                    });
                }
            }

            return modelUsage.OrderByDescending(m => m.Count).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get model usage data");
            throw;
        }
    }

    public async Task<List<ConversationStats>> GetTopConversationsByMessagesAsync(int count = 10)
    {
        try
        {
            return await _context.Conversations
                .Include(c => c.Messages)
                .Select(c => new ConversationStats
                {
                    Id = c.Id,
                    Title = c.Title,
                    MessageCount = c.Messages.Count,
                    TokenCount = c.Messages.Sum(m => (long)m.TokenCount),
                    LastActivity = c.Messages.Any()
                        ? c.Messages.Max(m => m.CreatedAt)
                        : c.CreatedAt
                })
                .Where(cs => cs.MessageCount > 0)
                .OrderByDescending(cs => cs.MessageCount)
                .Take(count)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get top conversations by messages");
            throw;
        }
    }

    public async Task<List<FileTypeStats>> GetFileTypeDistributionAsync()
    {
        try
        {
            return await _context.Files
                .GroupBy(f => f.ContentType)
                .Select(g => new FileTypeStats
                {
                    FileType = g.Key,
                    Count = g.Count(),
                    TotalSize = g.Sum(f => f.Size)
                })
                .OrderByDescending(fs => fs.Count)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get file type distribution");
            throw;
        }
    }

    public async Task<List<ActivityItem>> GetRecentActivityAsync(int count = 20)
    {
        try
        {
            var activities = new List<ActivityItem>();

            // Recent conversations
            var recentConversations = await _context.Conversations
                .OrderByDescending(c => c.CreatedAt)
                .Take(count / 2)
                .Select(c => new ActivityItem
                {
                    Type = "conversation_created",
                    Description = $"New conversation: {c.Title}",
                    Timestamp = c.CreatedAt,
                    ConversationId = c.Id
                })
                .ToListAsync();

            activities.AddRange(recentConversations);

            // Recent messages
            var recentMessages = await _context.Messages
                .Include(m => m.Conversation)
                .Where(m => m.Role == "user") // Only user messages for activity
                .OrderByDescending(m => m.CreatedAt)
                .Take(count / 2)
                .Select(m => new ActivityItem
                {
                    Type = "message_sent",
                    Description = $"Message sent in: {m.Conversation.Title}",
                    Timestamp = m.CreatedAt,
                    ConversationId = m.ConversationId
                })
                .ToListAsync();

            activities.AddRange(recentMessages);

            // Recent file uploads
            var recentFiles = await _context.Files
                .Include(f => f.Conversation)
                .OrderByDescending(f => f.UploadedAt)
                .Take(count / 4)
                .Select(f => new ActivityItem
                {
                    Type = "file_uploaded",
                    Description = $"File uploaded: {f.OriginalFileName}",
                    Timestamp = f.UploadedAt,
                    ConversationId = f.ConversationId
                })
                .ToListAsync();

            activities.AddRange(recentFiles);

            return activities
                .OrderByDescending(a => a.Timestamp)
                .Take(count)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get recent activity");
            throw;
        }
    }
}