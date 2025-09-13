using SampleBlazorAIChat.Models.Analytics;

namespace SampleBlazorAIChat.Services.Interfaces;

public interface IAnalyticsService
{
    Task<AnalyticsData> GetAnalyticsDataAsync();
    Task<List<ConversationTimelinePoint>> GetConversationsTimelineAsync(int days = 30);
    Task<List<ModelUsageData>> GetModelUsageAsync();
    Task<List<ConversationStats>> GetTopConversationsByMessagesAsync(int count = 10);
    Task<List<FileTypeStats>> GetFileTypeDistributionAsync();
    Task<List<ActivityItem>> GetRecentActivityAsync(int count = 20);
}