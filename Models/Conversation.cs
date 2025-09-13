namespace SampleBlazorAIChat.Models;

public class Conversation
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public List<Message> Messages { get; set; } = new();
    public List<ConversationFile> Files { get; set; } = new();
}