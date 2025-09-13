using SampleBlazorAIChat.Models;
using SampleBlazorAIChat.Models.Search;

namespace SampleBlazorAIChat.Services.Interfaces;

public interface IConversationSearchService
{
    Task<SearchResult> SearchConversationsAsync(SearchQuery query);
    Task<List<Conversation>> SearchByTextAsync(string searchTerm, int? limit = null);
    Task<List<Conversation>> SearchByDateRangeAsync(DateTime startDate, DateTime endDate);
    Task<List<Conversation>> SearchByModelAsync(string modelName);
    Task<List<Conversation>> SearchWithFilesAsync();
    Task<List<Conversation>> GetFavoriteConversationsAsync();
    Task<List<Conversation>> GetArchivedConversationsAsync();
    Task<List<string>> GetSearchSuggestionsAsync(string partialTerm);
    Task<SearchStatistics> GetSearchStatisticsAsync();
}