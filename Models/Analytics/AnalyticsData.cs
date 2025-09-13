namespace SampleBlazorAIChat.Models.Analytics;

public class AnalyticsData
{
    public int TotalConversations { get; set; }
    public int TotalMessages { get; set; }
    public long TotalTokens { get; set; }
    public int TotalFiles { get; set; }
    public List<ConversationTimelinePoint> ConversationsTimeline { get; set; } = new();
    public List<ModelUsageData> ModelUsage { get; set; } = new();
    public List<ConversationStats> TopConversationsByMessages { get; set; } = new();
    public List<FileTypeStats> FileTypeDistribution { get; set; } = new();
    public List<ActivityItem> RecentActivity { get; set; } = new();
}

public class ConversationTimelinePoint
{
    public DateTime Date { get; set; }
    public int Count { get; set; }
}

public class ModelUsageData
{
    public string Model { get; set; } = string.Empty;
    public int Count { get; set; }
    public long TotalTokens { get; set; }
}

public class ConversationStats
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int MessageCount { get; set; }
    public long TokenCount { get; set; }
    public DateTime LastActivity { get; set; }
}

public class FileTypeStats
{
    public string FileType { get; set; } = string.Empty;
    public int Count { get; set; }
    public long TotalSize { get; set; }
}

public class ActivityItem
{
    public string Type { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public int? ConversationId { get; set; }
}