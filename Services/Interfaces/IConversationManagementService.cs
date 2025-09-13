using SampleBlazorAIChat.Models;
using SampleBlazorAIChat.Models.Search;

namespace SampleBlazorAIChat.Services.Interfaces;

public interface IConversationManagementService
{
    Task<bool> ToggleFavoriteAsync(int conversationId);
    Task<bool> ArchiveConversationAsync(int conversationId);
    Task<bool> UnarchiveConversationAsync(int conversationId);
    Task<bool> UpdateConversationTitleAsync(int conversationId, string newTitle);
    Task<bool> DeleteConversationAsync(int conversationId);
    Task<bool> DuplicateConversationAsync(int conversationId);
    Task<int> BulkDeleteAsync(List<int> conversationIds);
    Task<int> BulkArchiveAsync(List<int> conversationIds);
    Task<int> BulkUnarchiveAsync(List<int> conversationIds);
    Task<ConversationStatistics> GetConversationStatisticsAsync(int conversationId);
    Task<List<Conversation>> GetSimilarConversationsAsync(int conversationId, int limit = 5);
    Task CleanupEmptyConversationsAsync();
}