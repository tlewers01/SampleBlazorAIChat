using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using MudBlazor;
using SampleBlazorAIChat.Services.Interfaces;
using SampleBlazorAIChat.Models;
using SampleBlazorAIChat.Models.Configuration;
using SampleBlazorAIChat.Components.Chat;

namespace SampleBlazorAIChat.Components.Pages;

public partial class Chat
{
    [Parameter] public int? ConversationId { get; set; }

    // Component references
    private ChatInput? chatInput;
    private ElementReference messagesContainer;

    // State
    private List<Message> messages = new();
    private bool isLoading = false;

    // AI Configuration - will be loaded from user settings
    private string selectedProvider = AIProviders.OpenAI;
    private string selectedModel = "gpt-3.5-turbo";

    protected override async Task OnInitializedAsync()
    {
        await LoadUserSettings();
    }

    private async Task LoadUserSettings()
    {
        try
        {
            var userSettings = await UserPreferenceService.GetUserSettingsAsync();

            // Set provider and model from user settings, with fallbacks to current defaults
            selectedProvider = !string.IsNullOrEmpty(userSettings.DefaultAIProvider)
                ? userSettings.DefaultAIProvider
                : AIProviders.OpenAI;

            selectedModel = !string.IsNullOrEmpty(userSettings.DefaultModel)
                ? userSettings.DefaultModel
                : "gpt-3.5-turbo";

            // Validate that the selected model is available for the selected provider
            var availableModels = GetAvailableModels();
            if (availableModels.Count > 0 && !availableModels.Contains(selectedModel))
            {
                // If the saved model isn't available for the provider, use the first available model
                selectedModel = availableModels.First();
            }

            StateHasChanged();
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Failed to load user settings: {ex.Message}", Severity.Warning);
            // Keep the hardcoded defaults if loading fails
        }
    }

    private async Task SendMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        try
        {
            isLoading = true;
            StateHasChanged();

            // Add user message to UI immediately
            var userMessage = new Message
            {
                Role = "user",
                Content = message,
                CreatedAt = DateTime.UtcNow
            };

            messages.Add(userMessage);
            StateHasChanged();
            await ScrollToBottom();

            // Get AI provider and send message
            var aiProvider = AIProviderFactory.GetProvider(selectedProvider);

            var parameters = new AIParameters
            {
                Model = selectedModel,
                Temperature = 0.7,
                MaxTokens = 4096
            };

            var response = await aiProvider.SendMessageAsync(messages, parameters);

            // Add AI response to UI
            var assistantMessage = new Message
            {
                Role = "assistant",
                Content = response,
                CreatedAt = DateTime.UtcNow
            };

            messages.Add(assistantMessage);

            StateHasChanged();
            await ScrollToBottom();
            chatInput?.ClearInput();
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Error sending message: {ex.Message}", Severity.Error);
        }
        finally
        {
            isLoading = false;
            StateHasChanged();
        }
    }

    private void OnProviderChanged(string provider)
    {
        selectedProvider = provider;
        // Auto-select appropriate model for provider
        selectedModel = provider switch
        {
            AIProviders.OpenAI => "gpt-3.5-turbo",
            AIProviders.Gemini => "gemini-pro",
            _ => selectedModel
        };
        StateHasChanged();
    }

    private List<string> GetAvailableModels()
    {
        if (AIProviders.AvailableModels.TryGetValue(selectedProvider, out var models))
        {
            return models;
        }
        return new List<string>();
    }

    private string GetModelDisplayText()
    {
        if (string.IsNullOrEmpty(selectedProvider) || string.IsNullOrEmpty(selectedModel))
            return "No model selected";

        return $"{selectedProvider} • {selectedModel}";
    }

    private async Task HandleFileAttachment()
    {
        // Placeholder for file attachment functionality (Phase 4)
        Snackbar.Add("File attachment coming in Phase 4!", Severity.Info);
        await Task.CompletedTask;
    }

    private async Task ScrollToBottom()
    {
        try
        {
            await Task.Delay(50); // Small delay to ensure content is rendered
            await JSRuntime.InvokeVoidAsync("scrollToBottom", messagesContainer);
        }
        catch (Exception)
        {
            // Ignore scroll errors
        }
    }
}