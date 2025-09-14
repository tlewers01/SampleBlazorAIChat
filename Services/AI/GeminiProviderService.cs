using DotnetGeminiSDK.Client;
using DotnetGeminiSDK.Config;
using DotnetGeminiSDK.Exceptions;
using DotnetGeminiSDK.Model.Request;
using SampleBlazorAIChat.Models;
using SampleBlazorAIChat.Models.Configuration;
using SampleBlazorAIChat.Services.Interfaces;

namespace SampleBlazorAIChat.Services.AI;

public class GeminiProviderService : IAIProviderService
{
    private readonly IUserPreferenceService _userPreferenceService;
    private readonly ILogger<GeminiProviderService> _logger;

    public string ProviderName => AIProviders.Gemini;

    public GeminiProviderService(
        IUserPreferenceService userPreferenceService,
        ILogger<GeminiProviderService> logger)
    {
        _userPreferenceService = userPreferenceService;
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
        _logger.LogInformation("Starting Gemini API key validation");

        try
        {
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                _logger.LogWarning("Gemini API key validation failed: Key is null or whitespace");
                return false;
            }

            // Log key format for debugging (safe logging - only length and first/last chars)
            var safeKeyDisplay = apiKey.Length > 8
                ? $"{apiKey[..4]}...{apiKey[^4..]} (length: {apiKey.Length})"
                : $"**** (length: {apiKey.Length})";
            _logger.LogInformation("Validating Gemini API key format: {SafeKey}", safeKeyDisplay);

            _logger.LogInformation("Creating GoogleGeminiConfig for validation");
            var config = new GoogleGeminiConfig
            {
                ApiKey = apiKey
            };

            _logger.LogInformation("Creating GeminiClient for validation");
            var client = new GeminiClient(config);

            // Note: SDK uses default model (likely gemini-pro) for TextPrompt validation
            // Rate limits may vary by model - consider using gemini-2.5-pro in production
            _logger.LogInformation("Sending test prompt to Gemini API (using SDK default model)");
            var response = await client.TextPrompt("Test", new GenerationConfig
            {
                Temperature = 0.1f,
                MaxOutputTokens = 10
            });

            _logger.LogInformation("Received response from Gemini API, analyzing response structure");

            if (response == null)
            {
                _logger.LogWarning("Gemini API validation failed: Response is null");
                return false;
            }

            _logger.LogInformation("Response received. Candidates count: {CandidatesCount}",
                response.Candidates?.Count ?? 0);

            if (response.Candidates == null || response.Candidates.Count == 0)
            {
                _logger.LogWarning("Gemini API validation failed: No candidates in response");
                return false;
            }

            var firstCandidate = response.Candidates[0];
            if (firstCandidate?.Content == null)
            {
                _logger.LogWarning("Gemini API validation failed: First candidate content is null");
                return false;
            }

            _logger.LogInformation("First candidate content parts count: {PartsCount}",
                firstCandidate.Content.Parts?.Count ?? 0);

            if (firstCandidate.Content.Parts == null || firstCandidate.Content.Parts.Count == 0)
            {
                _logger.LogWarning("Gemini API validation failed: No parts in first candidate content");
                return false;
            }

            var responseText = firstCandidate.Content.Parts[0]?.Text;
            var isValid = !string.IsNullOrEmpty(responseText);

            if (isValid)
            {
                _logger.LogInformation("Gemini API key validation successful. Response text length: {Length}",
                    responseText?.Length ?? 0);
            }
            else
            {
                _logger.LogWarning("Gemini API key validation failed: Response text is null or empty");
            }

            return isValid;
        }
        catch (GeminiModelNotFoundException modelEx)
        {
            _logger.LogError(modelEx, "Gemini API key validation failed: Model not found - {ModelName}",
                modelEx.ModelName ?? "Unknown model");
            return false;
        }
        catch (GeminiRateLimitException rateLimitEx)
        {
            _logger.LogError(rateLimitEx, "Gemini API key validation failed: Rate limit exceeded. Retry after: {RetryAfter}",
                rateLimitEx.RetryAfter);
            return false;
        }
        catch (GeminiSafetyException safetyEx)
        {
            _logger.LogError(safetyEx, "Gemini API key validation failed: Content blocked. Reasons: {BlockedReasons}",
                safetyEx.BlockedReasons != null ? string.Join(", ", safetyEx.BlockedReasons) : "Unknown");
            return false;
        }
        catch (GeminiException geminiEx)
        {
            _logger.LogError(geminiEx, "Gemini API key validation failed with Gemini-specific error: {Message}", geminiEx.Message);

            // Log any additional data from the exception
            if (geminiEx.Data?.Count > 0)
            {
                foreach (var item in geminiEx.Data.Keys)
                {
                    _logger.LogInformation("Gemini exception data - {Key}: {Value}", item, geminiEx.Data[item]);
                }
            }

            // Log inner exception if present
            if (geminiEx.InnerException != null)
            {
                _logger.LogError(geminiEx.InnerException, "Gemini exception inner error: {InnerMessage}", geminiEx.InnerException.Message);
            }

            return false;
        }
        catch (HttpRequestException httpEx)
        {
            _logger.LogError(httpEx, "Gemini API key validation failed with HTTP error: {Message} (Status: {StatusCode})",
                httpEx.Message, httpEx.Data.Contains("StatusCode") ? httpEx.Data["StatusCode"] : "Unknown");
            return false;
        }
        catch (TaskCanceledException timeoutEx)
        {
            _logger.LogError(timeoutEx, "Gemini API key validation failed due to timeout: {Message}",
                timeoutEx.Message);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Gemini API key validation failed with unexpected error: {ExceptionType} - {Message}",
                ex.GetType().Name, ex.Message);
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
        var aiProviderSettings = await _userPreferenceService.GetAIProviderSettingsAsync();
        if (string.IsNullOrEmpty(aiProviderSettings.GeminiApiKey))
            return null;

        var config = new GoogleGeminiConfig
        {
            ApiKey = aiProviderSettings.GeminiApiKey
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