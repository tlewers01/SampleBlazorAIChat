namespace SampleBlazorAIChat.Models;

public class Message
{
    public int Id { get; set; }
    public int ConversationId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty; // "user", "assistant", "system"
    public string? Model { get; set; }
    public int TokenCount { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation property
    public Conversation Conversation { get; set; } = null!;
}