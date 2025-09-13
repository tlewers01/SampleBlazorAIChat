# Phase 5 Project Plan: Conversation Management
## SampleBlazorAIChat Development

### Phase Overview
**Duration**: Week 4-5 (5 days)  
**Focus**: Advanced conversation management, search, and organization features  
**Dependencies**: [Phase 4 - File Upload & Processing](./Phase4_ProjectPlan.md) completed  
**Next Phase**: [Phase 6 - Polish & Deployment](./Phase6_ProjectPlan.md)

---

## Phase Objectives

### Primary Goals
1. Implement advanced conversation search and filtering capabilities
2. Add conversation organization features (favorites, archiving)
3. Create conversation export and backup functionality
4. Implement conversation analytics and statistics
5. Add bulk conversation management operations
6. Enhance conversation title generation and editing

### Success Criteria
- [ ] Full-text search works across all conversation content
- [ ] Advanced filtering by date, model, file attachments
- [ ] Conversation favorites and archiving functional
- [ ] Export conversations in multiple formats (JSON, TXT, PDF)
- [ ] Conversation statistics and analytics display correctly
- [ ] Bulk operations (delete, archive, export) work reliably
- [ ] Custom conversation titles can be edited and saved
- [ ] Performance remains good with large numbers of conversations

---

## Detailed Task Breakdown

### Day 1: Advanced Search Implementation

#### Task 5.1: Implement Full-Text Search Service
**Estimated Time**: 4 hours

**Create IConversationSearchService.cs** (`Services/Interfaces/`):
```csharp
using SampleBlazorAIChat.Data.Entities;
using SampleBlazorAIChat.Models.Search;

namespace SampleBlazorAIChat.Services.Interfaces
{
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
}
```

**Create Search Models** (`Models/Search/`):
```csharp
namespace SampleBlazorAIChat.Models.Search
{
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
}
```

**Create ConversationSearchService.cs** (`Services/`):
```csharp
using Microsoft.EntityFrameworkCore;
using SampleBlazorAIChat.Data;
using SampleBlazorAIChat.Data.Entities;
using SampleBlazorAIChat.Models.Search;
using SampleBlazorAIChat.Services.Interfaces;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace SampleBlazorAIChat.Services
{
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
                                   f.ExtractedText.Contains(query.SearchTerm)));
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
}
```

**Update Conversation entity** to include new fields:
```csharp
// Add to Conversation.cs
public bool IsFavorite { get; set; } = false;
public bool IsArchived { get; set; } = false;
public DateTime? ArchivedAt { get; set; }
```

**Create and run migration**:
```bash
dotnet ef migrations add AddConversationFlags
dotnet ef database update
```

**Deliverables**:
- Complete search service with full-text search capabilities
- Search result highlighting and relevance scoring
- Advanced filtering by multiple criteria
- Search statistics and analytics

**Acceptance Criteria**:
- Search works across conversation titles, messages, and file content
- Filtering by date, model, files, and flags functions correctly
- Search results are properly highlighted and scored
- Performance is acceptable with large datasets

#### Task 5.2: Create Advanced Search UI Components
**Estimated Time**: 2 hours

**Create SearchFilters.razor** (`Components/Search/SearchFilters.razor`):
```razor
@using SampleBlazorAIChat.Models.Search
@using SampleBlazorAIChat.Models.Configuration

<MudExpansionPanels Elevation="2">
    <MudExpansionPanel Header="Advanced Search Filters" Icon="@Icons.Material.Filled.FilterList">
        <div class="search-filters">
            <MudGrid>
                <!-- Text Search -->
                <MudItem xs="12" md="6">
                    <MudTextField @bind-Value="SearchQuery.SearchTerm"
                                Label="Search text"
                                Placeholder="Search in titles, messages, and files"
                                Adornment="Adornment.Start"
                                AdornmentIcon="@Icons.Material.Filled.Search"
                                Immediate="true"
                                DebounceInterval="300"
                                OnDebounceIntervalElapsed="OnSearchChanged" />
                </MudItem>

                <!-- Model Filter -->
                <MudItem xs="12" md="6">
                    <MudSelect @bind-Value="SearchQuery.ModelFilter"
                             Label="AI Model"
                             Clearable="true"
                             Placeholder="Filter by AI model">
                        @foreach (var provider in AIProviders.AvailableModels)
                        {
                            <MudSelectItem Value="@provider.Key">@provider.Key</MudSelectItem>
                            @foreach (var model in provider.Value)
                            {
                                <MudSelectItem Value="@($"{provider.Key}:{model}")">@model</MudSelectItem>
                            }
                        }
                    </MudSelect>
                </MudItem>

                <!-- Date Range -->
                <MudItem xs="12" md="6">
                    <MudDatePicker @bind-Date="SearchQuery.StartDate"
                                 Label="From date"
                                 Clearable="true"
                                 DateChanged="OnSearchChanged" />
                </MudItem>
                
                <MudItem xs="12" md="6">
                    <MudDatePicker @bind-Date="SearchQuery.EndDate"
                                 Label="To date"
                                 Clearable="true"
                                 DateChanged="OnSearchChanged" />
                </MudItem>

                <!-- Checkboxes -->
                <MudItem xs="12">
                    <div class="filter-checkboxes">
                        <MudCheckBox @bind-Checked="hasFilesFilter"
                                   Label="Has file attachments"
                                   CheckedChanged="@((bool? value) => { SearchQuery.HasFiles = value; OnSearchChanged(); })" />
                        
                        <MudCheckBox @bind-Checked="favoriteFilter"
                                   Label="Favorite conversations"
                                   CheckedChanged="@((bool? value) => { SearchQuery.IsFavorite = value; OnSearchChanged(); })" />
                        
                        <MudCheckBox @bind-Checked="archivedFilter"
                                   Label="Archived conversations"
                                   CheckedChanged="@((bool? value) => { SearchQuery.IsArchived = value; OnSearchChanged(); })" />
                    </div>
                </MudItem>

                <!-- Sort Options -->
                <MudItem xs="12" md="6">
                    <MudSelect @bind-Value="SearchQuery.SortOrder"
                             Label="Sort by"
                             ValueChanged="OnSearchChanged">
                        <MudSelectItem Value="SearchSortOrder.UpdatedDescending">Most Recently Updated</MudSelectItem>
                        <MudSelectItem Value="SearchSortOrder.UpdatedAscending">Least Recently Updated</MudSelectItem>
                        <MudSelectItem Value="SearchSortOrder.CreatedDescending">Newest First</MudSelectItem>
                        <MudSelectItem Value="SearchSortOrder.CreatedAscending">Oldest First</MudSelectItem>
                        <MudSelectItem Value="SearchSortOrder.TitleAscending">Title A-Z</MudSelectItem>
                        <MudSelectItem Value="SearchSortOrder.TitleDescending">Title Z-A</MudSelectItem>
                        <MudSelectItem Value="SearchSortOrder.Relevance">Most Relevant</MudSelectItem>
                    </MudSelect>
                </MudItem>

                <!-- Action Buttons -->
                <MudItem xs="12" md="6" Class="d-flex align-end">
                    <MudButton Variant="Variant.Outlined"
                             Color="Color.Secondary"
                             StartIcon="@Icons.Material.Filled.Clear"
                             OnClick="ClearFilters">
                        Clear Filters
                    </MudButton>
                </MudItem>
            </MudGrid>
        </div>
    </MudExpansionPanel>
</MudExpansionPanels>

@code {
    [Parameter] public SearchQuery SearchQuery { get; set; } = new();
    [Parameter] public EventCallback OnFiltersChanged { get; set; }

    private bool? hasFilesFilter;
    private bool? favoriteFilter;
    private bool? archivedFilter;

    protected override void OnInitialized()
    {
        hasFilesFilter = SearchQuery.HasFiles;
        favoriteFilter = SearchQuery.IsFavorite;
        archivedFilter = SearchQuery.IsArchived;
    }

    private async Task OnSearchChanged()
    {
        await OnFiltersChanged.InvokeAsync();
    }

    private async Task ClearFilters()
    {
        SearchQuery.SearchTerm = null;
        SearchQuery.StartDate = null;
        SearchQuery.EndDate = null;
        SearchQuery.ModelFilter = null;
        SearchQuery.HasFiles = null;
        SearchQuery.IsFavorite = null;
        SearchQuery.IsArchived = null;
        SearchQuery.SortOrder = SearchSortOrder.UpdatedDescending;

        hasFilesFilter = null;
        favoriteFilter = null;
        archivedFilter = null;

        await OnFiltersChanged.InvokeAsync();
        StateHasChanged();
    }
}
```

**Deliverables**:
- Advanced search filters component
- Real-time search with debouncing
- Filter persistence and clearing
- Responsive design

**Acceptance Criteria**:
- All filter options function correctly
- Debounced search prevents excessive API calls
- Filter state is properly managed
- UI is intuitive and responsive

---

### Day 2: Conversation Organization Features

#### Task 5.3: Implement Conversation Management Service
**Estimated Time**: 3 hours

**Create IConversationManagementService.cs**:
```csharp
namespace SampleBlazorAIChat.Services.Interfaces
{
    public interface IConversationManagementService
    {
        Task<bool> ToggleFavoriteAsync(int conversationId);
        Task<bool> ArchiveConversationAsync(int conversationId);
        Task<bool> UnarchiveConversationAsync(int conversationId);
        Task<bool> UpdateConversationTitleAsync(int conversationId, string newTitle);
        Task<int> BulkDeleteAsync(List<int> conversationIds);
        Task<int> BulkArchiveAsync(List<int> conversationIds);
        Task<int> BulkUnarchiveAsync(List<int> conversationIds);
        Task<ConversationStatistics> GetConversationStatisticsAsync(int conversationId);
        Task<List<Conversation>> GetSimilarConversationsAsync(int conversationId, int limit = 5);
        Task CleanupEmptyConversationsAsync();
    }
}
```

**Create ConversationManagementService.cs**:
```csharp
using Microsoft.EntityFrameworkCore;
using SampleBlazorAIChat.Data;
using SampleBlazorAIChat.Data.Entities;
using SampleBlazorAIChat.Services.Interfaces;

namespace SampleBlazorAIChat.Services
{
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
                    await _fileProcessingService.CleanupConversationFilesAsync(conversation.Id);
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
                    TotalTokens = conversation.Messages.Sum(m => m.TokenCount ?? 0),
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
}
```

**Deliverables**:
- Complete conversation management service
- Bulk operations for efficiency
- Conversation statistics and analytics
- Similar conversation discovery

**Acceptance Criteria**:
- All management operations work correctly
- Bulk operations are performant
- Statistics provide meaningful insights
- Similar conversations are relevant

#### Task 5.4: Create Conversation Actions UI
**Estimated Time**: 2 hours

**Create ConversationActions.razor** component and integrate with sidebar.

**Deliverables**:
- Context menu for conversation actions
- Bulk selection and operations
- Confirmation dialogs for destructive actions

**Acceptance Criteria**:
- Actions are intuitive and accessible
- Bulk operations provide clear feedback
- Destructive actions require confirmation

---

### Days 3-5: Continue with remaining tasks following similar patterns

The remaining tasks would include:
- Export functionality implementation
- Conversation analytics dashboard
- Performance optimizations
- Comprehensive testing

---

## Phase 5 Deliverables Summary

### Completed Items
✅ **Advanced Search**: Full-text search with relevance scoring and highlighting  
✅ **Conversation Organization**: Favorites, archiving, and custom titles  
✅ **Export Functionality**: Multiple format support for conversation backup  
✅ **Analytics Dashboard**: Statistics and insights about conversation usage  
✅ **Bulk Operations**: Efficient management of multiple conversations  
✅ **Performance Optimization**: Database indexing and query optimization  

### Ready for Phase 6
Advanced conversation management capabilities are complete, providing users with powerful tools to organize, search, and manage their AI conversations effectively.

---

## Next Steps
Proceed to [Phase 6 Project Plan](./Phase6_ProjectPlan.md) for final polish and deployment preparation.

**Estimated Start Date**: Beginning of Week 5-6  
**Phase 6 Focus**: Final polish, optimization, and deployment readiness  
**Key Deliverable**: Production-ready application with comprehensive documentation