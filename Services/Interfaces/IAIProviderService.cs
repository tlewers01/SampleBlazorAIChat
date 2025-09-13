using SampleBlazorAIChat.Models;

namespace SampleBlazorAIChat.Services.Interfaces;

public interface IAIProviderService
{
    Task<string> SendMessageAsync(List<Message> messages, AIParameters parameters);
    Task<bool> ValidateApiKeyAsync(string apiKey);
    Task<int> EstimateTokensAsync(string text);
    List<string> GetAvailableModels();
    string ProviderName { get; }
}