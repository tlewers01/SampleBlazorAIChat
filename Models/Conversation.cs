namespace SampleBlazorAIChat.Models;

public class Conversation
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string ModelUsed { get; set; } = string.Empty;
    public string? SystemPrompt { get; set; }

    // Conversation flags for organization
    public bool IsFavorite { get; set; } = false;
    public bool IsArchived { get; set; } = false;
    public DateTime? ArchivedAt { get; set; }

    // Navigation properties
    public List<Message> Messages { get; set; } = new();
    public List<ConversationFile> Files { get; set; } = new();
}