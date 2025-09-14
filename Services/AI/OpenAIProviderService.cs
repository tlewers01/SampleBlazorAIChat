using OpenAI.Chat;
using SampleBlazorAIChat.Models;
using SampleBlazorAIChat.Models.Configuration;
using SampleBlazorAIChat.Services.Interfaces;
using System.ClientModel;

namespace SampleBlazorAIChat.Services.AI;

public class OpenAIProviderService : IAIProviderService
{
    private readonly IUserPreferenceService _userPreferenceService;
    private readonly ILogger<OpenAIProviderService> _logger;
    private ChatClient? _chatClient;

    public string ProviderName => AIProviders.OpenAI;

    public OpenAIProviderService(
        IUserPreferenceService userPreferenceService,
        ILogger<OpenAIProviderService> logger)
    {
        _userPreferenceService = userPreferenceService;
        _logger = logger;
    }

    public async Task<string> SendMessageAsync(List<Message> messages, AIParameters parameters)
    {
        try
        {
            var client = await GetChatClientAsync(parameters.Model);
            if (client == null)
                throw new InvalidOperationException("OpenAI client not configured - API key missing");

            var chatMessages = ConvertToChatMessages(messages, parameters);

            var options = new ChatCompletionOptions
            {
                Temperature = (float)parameters.Temperature,
                MaxOutputTokenCount = parameters.MaxTokens
            };

            var completion = await client.CompleteChatAsync(chatMessages, options);

            if (completion?.Value?.Content?.Count > 0)
            {
                return completion.Value.Content[0].Text;
            }

            throw new InvalidOperationException("No response received from OpenAI");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending message to OpenAI");
            throw;
        }
    }

    public async Task<bool> ValidateApiKeyAsync(string apiKey)
    {
        try
        {
            var client = new ChatClient("gpt-3.5-turbo", new ApiKeyCredential(apiKey));

            // Test with minimal request
            var testMessages = new List<ChatMessage>
            {
                new UserChatMessage("Test")
            };

            var options = new ChatCompletionOptions
            {
                MaxOutputTokenCount = 5
            };

            var completion = await client.CompleteChatAsync(testMessages, options);
            return completion?.Value != null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "OpenAI API key validation failed");
            return false;
        }
    }

    public List<string> GetAvailableModels()
    {
        return AIProviders.AvailableModels[AIProviders.OpenAI];
    }

    public async Task<int> EstimateTokensAsync(string text)
    {
        // Simple estimation: ~4 characters per token
        // Note: Official tokenization requires tiktoken which isn't in the SDK yet
        await Task.CompletedTask;
        return (int)Math.Ceiling(text.Length / 4.0);
    }

    private async Task<ChatClient?> GetChatClientAsync(string model)
    {
        // Create new client for each request with specified model
        var aiProviderSettings = await _userPreferenceService.GetAIProviderSettingsAsync();
        if (string.IsNullOrEmpty(aiProviderSettings.OpenAIApiKey))
            return null;

        return new ChatClient(model, new ApiKeyCredential(aiProviderSettings.OpenAIApiKey));
    }

    private List<ChatMessage> ConvertToChatMessages(List<Message> messages, AIParameters parameters)
    {
        var chatMessages = new List<ChatMessage>();

        // Add system prompt if provided
        if (!string.IsNullOrEmpty(parameters.SystemPrompt))
        {
            chatMessages.Add(new SystemChatMessage(parameters.SystemPrompt));
        }

        // Convert messages
        foreach (var message in messages)
        {
            switch (message.Role.ToLowerInvariant())
            {
                case "user":
                    chatMessages.Add(new UserChatMessage(message.Content));
                    break;
                case "assistant":
                    chatMessages.Add(new AssistantChatMessage(message.Content));
                    break;
                case "system":
                    chatMessages.Add(new SystemChatMessage(message.Content));
                    break;
                default:
                    _logger.LogWarning("Unknown message role: {Role}", message.Role);
                    break;
            }
        }

        return chatMessages;
    }
}