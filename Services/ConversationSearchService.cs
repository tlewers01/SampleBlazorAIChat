using Microsoft.EntityFrameworkCore;
using SampleBlazorAIChat.Data;
using SampleBlazorAIChat.Models;
using SampleBlazorAIChat.Models.Search;
using SampleBlazorAIChat.Services.Interfaces;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace SampleBlazorAIChat.Services;

public class ConversationSearchService : IConversationSearchService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ConversationSearchService> _logger;

    public ConversationSearchService(
        ApplicationDbContext context,
        ILogger<ConversationSearchService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<SearchResult> SearchConversationsAsync(SearchQuery query)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            _logger.LogInformation("Performing conversation search with term: {SearchTerm}", query.SearchTerm);

            var queryable = _context.Conversations
                .Include(c => c.Messages)
                .Include(c => c.Files)
                .AsQueryable();

            // Apply filters
            queryable = ApplyFilters(queryable, query);

            // Get total count before pagination
            var totalCount = await queryable.CountAsync();

            // Apply sorting
            queryable = ApplySorting(queryable, query);

            // Apply pagination
            var conversations = await queryable
                .Skip((query.PageNumber - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync();

            // Process search results for highlighting
            var searchItems = await ProcessSearchResults(conversations, query);

            var result = new SearchResult
            {
                Conversations = searchItems,
                TotalCount = totalCount,
                PageCount = (int)Math.Ceiling((double)totalCount / query.PageSize),
                Query = query,
                SearchDuration = stopwatch.Elapsed
            };

            _logger.LogInformation("Search completed in {Duration}ms, found {Count} results",
                stopwatch.ElapsedMilliseconds, totalCount);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error performing conversation search");
            throw;
        }
    }

    public async Task<List<Conversation>> SearchByTextAsync(string searchTerm, int? limit = null)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return new List<Conversation>();

        var queryable = _context.Conversations
            .Include(c => c.Messages)
            .Where(c => c.Title.Contains(searchTerm) ||
                       c.Messages.Any(m => m.Content.Contains(searchTerm)));

        if (limit.HasValue)
            queryable = queryable.Take(limit.Value);

        return await queryable.OrderByDescending(c => c.UpdatedAt).ToListAsync();
    }

    public async Task<List<Conversation>> SearchByDateRangeAsync(DateTime startDate, DateTime endDate)
    {
        return await _context.Conversations
            .Include(c => c.Messages)
            .Where(c => c.CreatedAt >= startDate && c.CreatedAt <= endDate)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<Conversation>> SearchByModelAsync(string modelName)
    {
        return await _context.Conversations
            .Include(c => c.Messages)
            .Where(c => c.ModelUsed.Contains(modelName))
            .OrderByDescending(c => c.UpdatedAt)
            .ToListAsync();
    }

    public async Task<List<Conversation>> SearchWithFilesAsync()
    {
        return await _context.Conversations
            .Include(c => c.Messages)
            .Include(c => c.Files)
            .Where(c => c.Files.Any())
            .OrderByDescending(c => c.UpdatedAt)
            .ToListAsync();
    }

    public async Task<List<Conversation>> GetFavoriteConversationsAsync()
    {
        return await _context.Conversations
            .Include(c => c.Messages)
            .Where(c => c.IsFavorite)
            .OrderByDescending(c => c.UpdatedAt)
            .ToListAsync();
    }

    public async Task<List<Conversation>> GetArchivedConversationsAsync()
    {
        return await _context.Conversations
            .Include(c => c.Messages)
            .Where(c => c.IsArchived)
            .OrderByDescending(c => c.UpdatedAt)
            .ToListAsync();
    }

    public async Task<List<string>> GetSearchSuggestionsAsync(string partialTerm)
    {
        if (string.IsNullOrWhiteSpace(partialTerm) || partialTerm.Length < 2)
            return new List<string>();

        var suggestions = await _context.Conversations
            .Where(c => c.Title.Contains(partialTerm))
            .Select(c => c.Title)
            .Distinct()
            .Take(10)
            .ToListAsync();

        return suggestions;
    }

    public async Task<SearchStatistics> GetSearchStatisticsAsync()
    {
        var stats = new SearchStatistics();

        stats.TotalConversations = await _context.Conversations.CountAsync();
        stats.TotalMessages = await _context.Messages.CountAsync();
        stats.ConversationsWithFiles = await _context.Conversations.CountAsync(c => c.Files.Any());
        stats.FavoriteConversations = await _context.Conversations.CountAsync(c => c.IsFavorite);
        stats.ArchivedConversations = await _context.Conversations.CountAsync(c => c.IsArchived);

        // Model usage statistics
        stats.ModelUsageCount = await _context.Conversations
            .Where(c => !string.IsNullOrEmpty(c.ModelUsed))
            .GroupBy(c => c.ModelUsed)
            .ToDictionaryAsync(g => g.Key, g => g.Count());

        // Date range
        stats.OldestConversation = await _context.Conversations.MinAsync(c => (DateTime?)c.CreatedAt);
        stats.NewestConversation = await _context.Conversations.MaxAsync(c => (DateTime?)c.CreatedAt);

        return stats;
    }

    private IQueryable<Conversation> ApplyFilters(IQueryable<Conversation> queryable, SearchQuery query)
    {
        // Text search
        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            queryable = queryable.Where(c =>
                c.Title.Contains(query.SearchTerm) ||
                c.Messages.Any(m => m.Content.Contains(query.SearchTerm)) ||
                c.Files.Any(f => f.FileName.Contains(query.SearchTerm) ||
                               (f.ExtractedText != null && f.ExtractedText.Contains(query.SearchTerm))));
        }

        // Date range
        if (query.StartDate.HasValue)
            queryable = queryable.Where(c => c.CreatedAt >= query.StartDate.Value);

        if (query.EndDate.HasValue)
            queryable = queryable.Where(c => c.CreatedAt <= query.EndDate.Value);

        // Model filter
        if (!string.IsNullOrWhiteSpace(query.ModelFilter))
            queryable = queryable.Where(c => c.ModelUsed.Contains(query.ModelFilter));

        // File filter
        if (query.HasFiles.HasValue)
        {
            if (query.HasFiles.Value)
                queryable = queryable.Where(c => c.Files.Any());
            else
                queryable = queryable.Where(c => !c.Files.Any());
        }

        // Favorite filter
        if (query.IsFavorite.HasValue)
            queryable = queryable.Where(c => c.IsFavorite == query.IsFavorite.Value);

        // Archive filter
        if (query.IsArchived.HasValue)
            queryable = queryable.Where(c => c.IsArchived == query.IsArchived.Value);

        return queryable;
    }

    private IQueryable<Conversation> ApplySorting(IQueryable<Conversation> queryable, SearchQuery query)
    {
        return query.SortOrder switch
        {
            SearchSortOrder.UpdatedDescending => queryable.OrderByDescending(c => c.UpdatedAt),
            SearchSortOrder.UpdatedAscending => queryable.OrderBy(c => c.UpdatedAt),
            SearchSortOrder.CreatedDescending => queryable.OrderByDescending(c => c.CreatedAt),
            SearchSortOrder.CreatedAscending => queryable.OrderBy(c => c.CreatedAt),
            SearchSortOrder.TitleAscending => queryable.OrderBy(c => c.Title),
            SearchSortOrder.TitleDescending => queryable.OrderByDescending(c => c.Title),
            SearchSortOrder.Relevance => queryable.OrderByDescending(c => c.UpdatedAt), // Simplified relevance
            _ => queryable.OrderByDescending(c => c.UpdatedAt)
        };
    }

    private async Task<List<ConversationSearchItem>> ProcessSearchResults(List<Conversation> conversations, SearchQuery query)
    {
        var searchItems = new List<ConversationSearchItem>();

        foreach (var conversation in conversations)
        {
            var searchItem = new ConversationSearchItem
            {
                Conversation = conversation,
                RelevanceScore = CalculateRelevanceScore(conversation, query)
            };

            // Find matching messages for highlighting
            if (!string.IsNullOrWhiteSpace(query.SearchTerm))
            {
                searchItem.MessageMatches = FindMessageMatches(conversation.Messages, query.SearchTerm);
            }

            searchItems.Add(searchItem);
        }

        return searchItems;
    }

    private double CalculateRelevanceScore(Conversation conversation, SearchQuery query)
    {
        if (string.IsNullOrWhiteSpace(query.SearchTerm))
            return 1.0;

        double score = 0;

        // Title match scores higher
        if (conversation.Title.Contains(query.SearchTerm, StringComparison.OrdinalIgnoreCase))
            score += 10;

        // Recent conversations score higher
        var daysSinceUpdate = (DateTime.UtcNow - conversation.UpdatedAt).TotalDays;
        score += Math.Max(0, 5 - (daysSinceUpdate / 7)); // Diminishing score over weeks

        // More messages indicate more content
        score += Math.Min(conversation.Messages.Count * 0.1, 2);

        return score;
    }

    private List<MessageSearchMatch> FindMessageMatches(List<Message> messages, string searchTerm)
    {
        var matches = new List<MessageSearchMatch>();

        foreach (var message in messages.Where(m => m.Content.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)))
        {
            var match = new MessageSearchMatch
            {
                Message = message,
                HighlightedContent = HighlightSearchTerm(message.Content, searchTerm),
                MatchPosition = message.Content.IndexOf(searchTerm, StringComparison.OrdinalIgnoreCase)
            };

            matches.Add(match);
        }

        return matches.Take(3).ToList(); // Limit to first 3 matches per conversation
    }

    private string HighlightSearchTerm(string content, string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return content;

        var regex = new Regex(Regex.Escape(searchTerm), RegexOptions.IgnoreCase);
        return regex.Replace(content, match => $"<mark>{match.Value}</mark>");
    }
}