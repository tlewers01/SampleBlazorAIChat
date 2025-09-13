namespace SampleBlazorAIChat.Models;

public class AIParameters
{
    public double Temperature { get; set; } = 0.7;
    public int MaxTokens { get; set; } = 4096;
    public string? SystemPrompt { get; set; }
    public string Model { get; set; } = string.Empty;
}