using DotnetGeminiSDK.Client;
using DotnetGeminiSDK.Config;
using SampleBlazorAIChat.Models;
using SampleBlazorAIChat.Models.Configuration;
using SampleBlazorAIChat.Services.Interfaces;

namespace SampleBlazorAIChat.Services.AI;

public class GeminiProviderService : IAIProviderService
{
    private readonly IConfigurationService _configService;
    private readonly ILogger<GeminiProviderService> _logger;

    public string ProviderName => AIProviders.Gemini;

    public GeminiProviderService(
        IConfigurationService configService,
        ILogger<GeminiProviderService> logger)
    {
        _configService = configService;
        _logger = logger;
    }

    public async Task<string> SendMessageAsync(List<Message> messages, AIParameters parameters)
    {
        try
        {
            var client = await GetGeminiClientAsync();
            if (client == null)
                throw new InvalidOperationException("Gemini client not configured - API key missing");

            var prompt = BuildPromptFromMessages(messages, parameters);

            // Use the TextPrompt method from DotnetGeminiSDK
            var response = await client.TextPrompt(prompt);

            var responseText = response?.Candidates?[0]?.Content?.Parts?[0]?.Text;
            if (string.IsNullOrEmpty(responseText))
                throw new InvalidOperationException("No response received from Gemini");

            return responseText;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending message to Gemini");
            throw;
        }
    }

    public async Task<bool> ValidateApiKeyAsync(string apiKey)
    {
        try
        {
            var config = new GoogleGeminiConfig
            {
                ApiKey = apiKey
            };
            var client = new GeminiClient(config);

            // Test with minimal request
            var response = await client.TextPrompt("Test");
            var responseText = response?.Candidates?[0]?.Content?.Parts?[0]?.Text;
            return !string.IsNullOrEmpty(responseText);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Gemini API key validation failed");
            return false;
        }
    }

    public List<string> GetAvailableModels()
    {
        return AIProviders.AvailableModels[AIProviders.Gemini];
    }

    public async Task<int> EstimateTokensAsync(string text)
    {
        // Simple estimation for Gemini
        await Task.CompletedTask;
        return (int)Math.Ceiling(text.Length / 4.0);
    }

    private async Task<GeminiClient?> GetGeminiClientAsync()
    {
        var apiKey = await _configService.GetEncryptedValueAsync(ConfigurationKeys.GeminiApiKey);
        if (string.IsNullOrEmpty(apiKey))
            return null;

        var config = new GoogleGeminiConfig
        {
            ApiKey = apiKey
        };
        return new GeminiClient(config);
    }

    private string BuildPromptFromMessages(List<Message> messages, AIParameters parameters)
    {
        var promptParts = new List<string>();

        // Add system prompt if provided
        if (!string.IsNullOrEmpty(parameters.SystemPrompt))
        {
            promptParts.Add($"System: {parameters.SystemPrompt}");
        }

        // Convert conversation to single prompt format (Gemini works better with conversation-style prompts)
        foreach (var message in messages.OrderBy(m => m.CreatedAt))
        {
            var roleLabel = message.Role.ToLowerInvariant() switch
            {
                "user" => "Human",
                "assistant" => "Assistant",
                "system" => "System",
                _ => message.Role
            };

            promptParts.Add($"{roleLabel}: {message.Content}");
        }

        // Add assistant prompt to get response
        promptParts.Add("Assistant:");

        return string.Join("\n\n", promptParts);
    }
}