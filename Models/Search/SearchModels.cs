namespace SampleBlazorAIChat.Models.Search;

public class SearchQuery
{
    public string? SearchTerm { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? ModelFilter { get; set; }
    public bool? HasFiles { get; set; }
    public bool? IsFavorite { get; set; }
    public bool? IsArchived { get; set; }
    public SearchSortOrder SortOrder { get; set; } = SearchSortOrder.UpdatedDescending;
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class SearchResult
{
    public List<ConversationSearchItem> Conversations { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageCount { get; set; }
    public SearchQuery Query { get; set; } = new();
    public TimeSpan SearchDuration { get; set; }
}

public class ConversationSearchItem
{
    public Conversation Conversation { get; set; } = null!;
    public List<MessageSearchMatch> MessageMatches { get; set; } = new();
    public double RelevanceScore { get; set; }
}

public class MessageSearchMatch
{
    public Message Message { get; set; } = null!;
    public string HighlightedContent { get; set; } = string.Empty;
    public int MatchPosition { get; set; }
}

public class SearchStatistics
{
    public int TotalConversations { get; set; }
    public int TotalMessages { get; set; }
    public int ConversationsWithFiles { get; set; }
    public int FavoriteConversations { get; set; }
    public int ArchivedConversations { get; set; }
    public Dictionary<string, int> ModelUsageCount { get; set; } = new();
    public DateTime? OldestConversation { get; set; }
    public DateTime? NewestConversation { get; set; }
}

public class ConversationStatistics
{
    public int ConversationId { get; set; }
    public int MessageCount { get; set; }
    public int UserMessageCount { get; set; }
    public int AssistantMessageCount { get; set; }
    public int FileCount { get; set; }
    public int TotalTokens { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string ModelUsed { get; set; } = string.Empty;
    public bool HasSystemPrompt { get; set; }
    public bool IsFavorite { get; set; }
    public bool IsArchived { get; set; }
}

public enum SearchSortOrder
{
    UpdatedDescending,
    UpdatedAscending,
    CreatedDescending,
    CreatedAscending,
    TitleAscending,
    TitleDescending,
    Relevance
}