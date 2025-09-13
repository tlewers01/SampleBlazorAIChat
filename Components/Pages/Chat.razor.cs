using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Forms;
using SampleBlazorAIChat.Services.Interfaces;
using SampleBlazorAIChat.Models;
using SampleBlazorAIChat.Models.Configuration;

namespace SampleBlazorAIChat.Components.Pages;

public partial class Chat
{
    [Inject] private IAIProviderFactory AIProviderFactory { get; set; } = null!;

    private string _currentMessage = string.Empty;
    private string _selectedModel = "gpt-3.5-turbo";
    private string _selectedProvider = AIProviders.OpenAI;
    private bool _isLoading = false;
    private IBrowserFile? _attachedFile;
    private readonly List<ChatMessage> _messages = new();

    private async Task SendMessage()
    {
        if (string.IsNullOrWhiteSpace(_currentMessage) || _isLoading)
            return;

        var userMessage = _currentMessage.Trim();
        _currentMessage = string.Empty;

        // Add user message
        _messages.Add(new ChatMessage
        {
            Content = userMessage,
            IsUser = true,
            Timestamp = DateTime.Now
        });

        _isLoading = true;
        StateHasChanged();

        try
        {
            // Get AI provider and send message
            var aiProvider = AIProviderFactory.GetProvider(_selectedProvider);

            // Convert chat messages to Message objects
            var messages = _messages.Where(m => m.IsUser).Select(m => new Message
            {
                Content = m.Content,
                Role = "user",
                CreatedAt = m.Timestamp
            }).ToList();

            // Add current user message
            messages.Add(new Message
            {
                Content = userMessage,
                Role = "user",
                CreatedAt = DateTime.Now
            });

            var parameters = new AIParameters
            {
                Model = _selectedModel,
                Temperature = 0.7,
                MaxTokens = 4096
            };

            var response = await aiProvider.SendMessageAsync(messages, parameters);

            // Add AI response
            _messages.Add(new ChatMessage
            {
                Content = response,
                IsUser = false,
                Timestamp = DateTime.Now
            });
        }
        catch (Exception ex)
        {
            _messages.Add(new ChatMessage
            {
                Content = $"Error communicating with AI service: {ex.Message}",
                IsUser = false,
                Timestamp = DateTime.Now
            });
        }
        finally
        {
            _isLoading = false;
            StateHasChanged();
        }
    }

    private async Task OnKeyPress(KeyboardEventArgs e)
    {
        if (e.Key == "Enter" && !e.ShiftKey)
        {
            await SendMessage();
        }
    }

    private void OnFileSelected(IBrowserFile? file)
    {
        _attachedFile = file;
        StateHasChanged();
    }

    private class ChatMessage
    {
        public string Content { get; set; } = string.Empty;
        public bool IsUser { get; set; }
        public DateTime Timestamp { get; set; }
    }
}