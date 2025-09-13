# Phase 3 Project Plan: Chat UI & Messaging
## SampleBlazorAIChat Development

### Phase Overview
**Duration**: Week 2-3 (5 days)  
**Focus**: Implement chat user interface and messaging functionality  
**Dependencies**: [Phase 2 - AI Service Integration](./Phase2_ProjectPlan.md) completed  
**Next Phase**: [Phase 4 - File Upload & Processing](./Phase4_ProjectPlan.md)

---

## Phase Objectives

### Primary Goals
1. Create responsive chat interface with message bubbles
2. Implement real-time message display and conversation flow
3. Add Markdown rendering for AI responses with syntax highlighting
4. Create model selection interface for switching AI providers
5. Implement chat input with send functionality
6. Add conversation sidebar for navigation

### Success Criteria
- [ ] Messages display correctly in chat bubble format
- [ ] Markdown rendering works for AI responses
- [ ] Code syntax highlighting functions properly
- [ ] Model switching between OpenAI and Gemini works
- [ ] Chat input sends messages and displays responses
- [ ] Conversation sidebar shows recent conversations
- [ ] Responsive design works on mobile and desktop
- [ ] Real-time message updates without page refresh

---

## Detailed Task Breakdown

### Day 1: Chat Layout & Basic Components

#### Task 3.1: Install Additional NuGet Packages
**Estimated Time**: 1 hour
```bash
# Install Markdown rendering
dotnet add package Markdig
dotnet add package Markdig.SyntaxHighlighting

# Install additional MudBlazor components if needed
dotnet add package Prism.Highlighting
```

**Update Program.cs** to configure Markdig:
```csharp
using Markdig;

// Add Markdig services
builder.Services.AddSingleton<MarkdownPipeline>(provider =>
{
    return new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .UseSyntaxHighlighting()
        .Build();
});
```

**Deliverables**:
- Markdown processing packages installed
- Syntax highlighting configured
- Services registered for DI

**Acceptance Criteria**:
- Packages install without conflicts
- Markdig pipeline configured properly
- Application builds with new dependencies

#### Task 3.2: Create Chat Layout Structure
**Estimated Time**: 3 hours

**Update Chat.razor** (`Pages/Chat.razor`):
```razor
@page "/chat"
@page "/chat/{ConversationId:int}"
@using SampleBlazorAIChat.Services.Interfaces
@inject IChatService ChatService
@inject IJSRuntime JSRuntime
@inject ISnackbar Snackbar

<PageTitle>Chat - AI Chatbot</PageTitle>

<MudContainer MaxWidth="MaxWidth.ExtraLarge" Class="chat-container">
    <MudGrid>
        <!-- Conversation Sidebar -->
        <MudItem xs="12" md="3" Class="conversation-sidebar">
            <ConversationSidebar @ref="conversationSidebar" 
                               OnConversationSelected="LoadConversation" 
                               OnNewConversation="CreateNewConversation" />
        </MudItem>

        <!-- Main Chat Area -->
        <MudItem xs="12" md="9" Class="chat-main">
            <MudPaper Class="chat-paper" Elevation="2">
                <!-- Chat Header -->
                <ChatHeader CurrentConversation="@currentConversation" 
                          SelectedProvider="@selectedProvider"
                          SelectedModel="@selectedModel"
                          OnProviderChanged="OnProviderChanged"
                          OnModelChanged="OnModelChanged" />

                <!-- Messages Area -->
                <div class="messages-container" @ref="messagesContainer">
                    <ChatMessages Messages="@messages" IsLoading="@isLoading" />
                </div>

                <!-- Chat Input -->
                <ChatInput @ref="chatInput"
                         OnSendMessage="SendMessage"
                         IsDisabled="@(isLoading || currentConversation == null)" />
            </MudPaper>
        </MudItem>
    </MudGrid>
</MudContainer>

@code {
    [Parameter] public int? ConversationId { get; set; }

    private ConversationSidebar conversationSidebar = null!;
    private ChatInput chatInput = null!;
    private ElementReference messagesContainer;

    private Conversation? currentConversation;
    private List<Message> messages = new();
    private bool isLoading = false;
    private string selectedProvider = "OpenAI";
    private string selectedModel = "gpt-3.5-turbo";

    protected override async Task OnInitializedAsync()
    {
        if (ConversationId.HasValue)
        {
            await LoadConversation(ConversationId.Value);
        }
        else
        {
            await CreateNewConversation();
        }
    }

    private async Task LoadConversation(int conversationId)
    {
        try
        {
            currentConversation = await ChatService.GetConversationAsync(conversationId);
            if (currentConversation != null)
            {
                messages = currentConversation.Messages.ToList();
                StateHasChanged();
                await ScrollToBottom();
            }
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Error loading conversation: {ex.Message}", Severity.Error);
        }
    }

    private async Task CreateNewConversation()
    {
        try
        {
            currentConversation = await ChatService.CreateConversationAsync();
            messages.Clear();
            StateHasChanged();
            conversationSidebar?.RefreshConversations();
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Error creating conversation: {ex.Message}", Severity.Error);
        }
    }

    private async Task SendMessage(string message)
    {
        if (currentConversation == null || string.IsNullOrWhiteSpace(message))
            return;

        try
        {
            isLoading = true;
            StateHasChanged();

            // Add user message to UI immediately
            messages.Add(new Message
            {
                Role = "user",
                Content = message,
                Timestamp = DateTime.Now
            });
            StateHasChanged();
            await ScrollToBottom();

            // Send to AI and get response
            var response = await ChatService.SendMessageAsync(
                currentConversation.Id, 
                message, 
                selectedProvider, 
                selectedModel);

            // Add AI response to UI
            messages.Add(new Message
            {
                Role = "assistant",
                Content = response,
                Timestamp = DateTime.Now
            });

            // Update conversation title if needed
            if (currentConversation.Title == "New Conversation")
            {
                await ChatService.GenerateTitleAsync(currentConversation.Id);
                conversationSidebar?.RefreshConversations();
            }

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
        // Update available models based on provider
        selectedModel = provider == "OpenAI" ? "gpt-3.5-turbo" : "gemini-pro";
        StateHasChanged();
    }

    private void OnModelChanged(string model)
    {
        selectedModel = model;
        StateHasChanged();
    }

    private async Task ScrollToBottom()
    {
        await JSRuntime.InvokeVoidAsync("scrollToBottom", messagesContainer);
    }
}
```

**Create Chat.razor.css**:
```css
.chat-container {
    height: calc(100vh - 120px);
    padding: 16px;
}

.conversation-sidebar {
    height: 100%;
}

.chat-main {
    height: 100%;
}

.chat-paper {
    height: 100%;
    display: flex;
    flex-direction: column;
}

.messages-container {
    flex: 1;
    overflow-y: auto;
    padding: 16px;
    max-height: calc(100vh - 300px);
}

@media (max-width: 960px) {
    .conversation-sidebar {
        display: none;
    }
    
    .chat-main {
        width: 100%;
    }
}
```

**Add JavaScript to wwwroot/js/chat.js**:
```javascript
window.scrollToBottom = (element) => {
    element.scrollTop = element.scrollHeight;
};
```

**Update _Host.cshtml** to include JavaScript:
```html
<script src="~/js/chat.js"></script>
```

**Deliverables**:
- Complete chat page layout with responsive design
- Chat container structure with sidebar and main area
- JavaScript helper for scroll functionality
- CSS styling for chat interface

**Acceptance Criteria**:
- Layout displays correctly on desktop and mobile
- Responsive design adapts to different screen sizes
- Chat area properly structured for message display
- Scroll functionality works for message container

#### Task 3.3: Create Message Bubble Components
**Estimated Time**: 2 hours

**Create MessageBubble.razor** (`Components/Chat/MessageBubble.razor`):
```razor
@using Markdig
@using SampleBlazorAIChat.Data.Entities
@inject MarkdownPipeline MarkdownPipeline

<div class="message-bubble @GetMessageClass()">
    <div class="message-header">
        <MudIcon Icon="@GetMessageIcon()" Size="Size.Small" Class="message-icon" />
        <MudText Typo="Typo.caption" Class="message-role">@GetDisplayRole()</MudText>
        <MudSpacer />
        <MudText Typo="Typo.caption" Class="message-timestamp">
            @Message.Timestamp.ToString("HH:mm")
        </MudText>
    </div>
    
    <div class="message-content">
        @if (Message.Role == "assistant")
        {
            @((MarkupString)RenderMarkdown(Message.Content))
        }
        else
        {
            <MudText Typo="Typo.body1">@Message.Content</MudText>
        }
    </div>
    
    @if (Message.Role == "assistant")
    {
        <div class="message-actions">
            <MudIconButton Icon="@Icons.Material.Filled.ContentCopy" 
                         Size="Size.Small" 
                         OnClick="@(() => CopyToClipboard(Message.Content))"
                         Title="Copy message" />
        </div>
    }
</div>

@code {
    [Parameter, EditorRequired] public Message Message { get; set; } = null!;
    [Parameter] public EventCallback<string> OnCopyMessage { get; set; }

    private string GetMessageClass()
    {
        return Message.Role switch
        {
            "user" => "user-message",
            "assistant" => "assistant-message",
            "system" => "system-message",
            _ => "unknown-message"
        };
    }

    private string GetMessageIcon()
    {
        return Message.Role switch
        {
            "user" => Icons.Material.Filled.Person,
            "assistant" => Icons.Material.Filled.SmartToy,
            "system" => Icons.Material.Filled.Settings,
            _ => Icons.Material.Filled.Message
        };
    }

    private string GetDisplayRole()
    {
        return Message.Role switch
        {
            "user" => "You",
            "assistant" => "AI Assistant",
            "system" => "System",
            _ => "Unknown"
        };
    }

    private string RenderMarkdown(string content)
    {
        try
        {
            return Markdown.ToHtml(content, MarkdownPipeline);
        }
        catch (Exception)
        {
            // Fallback to plain text if markdown parsing fails
            return System.Net.WebUtility.HtmlEncode(content);
        }
    }

    private async Task CopyToClipboard(string text)
    {
        await OnCopyMessage.InvokeAsync(text);
    }
}
```

**Create MessageBubble.razor.css**:
```css
.message-bubble {
    margin-bottom: 16px;
    padding: 12px 16px;
    border-radius: 12px;
    max-width: 80%;
    position: relative;
}

.user-message {
    background-color: var(--mud-palette-primary);
    color: var(--mud-palette-primary-text);
    margin-left: auto;
    margin-right: 0;
}

.assistant-message {
    background-color: var(--mud-palette-surface);
    border: 1px solid var(--mud-palette-divider);
    margin-left: 0;
    margin-right: auto;
}

.system-message {
    background-color: var(--mud-palette-warning-lighten);
    color: var(--mud-palette-warning-darken);
    margin: 0 auto;
    text-align: center;
    max-width: 60%;
}

.message-header {
    display: flex;
    align-items: center;
    margin-bottom: 8px;
    opacity: 0.8;
}

.message-icon {
    margin-right: 8px;
}

.message-content {
    word-wrap: break-word;
    line-height: 1.5;
}

.message-content pre {
    background-color: var(--mud-palette-grey-lighten-4);
    padding: 12px;
    border-radius: 6px;
    overflow-x: auto;
    margin: 8px 0;
}

.message-content code {
    background-color: var(--mud-palette-grey-lighten-4);
    padding: 2px 4px;
    border-radius: 3px;
    font-family: 'Consolas', 'Monaco', 'Courier New', monospace;
}

.message-content blockquote {
    border-left: 4px solid var(--mud-palette-primary);
    padding-left: 12px;
    margin: 8px 0;
    opacity: 0.8;
}

.message-actions {
    margin-top: 8px;
    opacity: 0;
    transition: opacity 0.2s;
}

.message-bubble:hover .message-actions {
    opacity: 1;
}

.message-timestamp {
    font-size: 0.75rem;
    opacity: 0.6;
}

@media (max-width: 600px) {
    .message-bubble {
        max-width: 95%;
    }
}
```

**Deliverables**:
- Message bubble component with role-based styling
- Markdown rendering for AI responses
- Copy functionality for messages
- Responsive design for mobile devices

**Acceptance Criteria**:
- Messages display with appropriate styling for each role
- Markdown renders correctly with code highlighting
- Copy functionality works for assistant messages
- Mobile responsive design functions properly

---

### Day 2: Chat Messages & Input Components

#### Task 3.4: Create ChatMessages Component
**Estimated Time**: 2 hours

**Create ChatMessages.razor** (`Components/Chat/ChatMessages.razor`):
```razor
@using SampleBlazorAIChat.Data.Entities
@inject IJSRuntime JSRuntime
@inject ISnackbar Snackbar

<div class="chat-messages">
    @if (!Messages.Any() && !IsLoading)
    {
        <div class="empty-chat">
            <MudIcon Icon="@Icons.Material.Filled.Chat" Size="Size.Large" Class="empty-icon" />
            <MudText Typo="Typo.h6" Class="empty-title">Start a conversation</MudText>
            <MudText Typo="Typo.body2" Class="empty-subtitle">
                Send a message to begin chatting with the AI assistant
            </MudText>
        </div>
    }
    
    @foreach (var message in Messages)
    {
        <MessageBubble Message="@message" OnCopyMessage="@CopyToClipboard" />
    }
    
    @if (IsLoading)
    {
        <div class="typing-indicator">
            <div class="typing-bubble">
                <div class="typing-dots">
                    <span></span>
                    <span></span>
                    <span></span>
                </div>
                <MudText Typo="Typo.caption" Class="typing-text">AI is thinking...</MudText>
            </div>
        </div>
    }
</div>

@code {
    [Parameter] public List<Message> Messages { get; set; } = new();
    [Parameter] public bool IsLoading { get; set; }

    private async Task CopyToClipboard(string text)
    {
        try
        {
            await JSRuntime.InvokeVoidAsync("navigator.clipboard.writeText", text);
            Snackbar.Add("Message copied to clipboard", Severity.Success);
        }
        catch (Exception)
        {
            // Fallback for browsers that don't support clipboard API
            Snackbar.Add("Could not copy to clipboard", Severity.Warning);
        }
    }
}
```

**Create ChatMessages.razor.css**:
```css
.chat-messages {
    display: flex;
    flex-direction: column;
    gap: 8px;
    padding: 16px 0;
}

.empty-chat {
    display: flex;
    flex-direction: column;
    align-items: center;
    justify-content: center;
    height: 300px;
    text-align: center;
    opacity: 0.6;
}

.empty-icon {
    margin-bottom: 16px;
    opacity: 0.4;
}

.empty-title {
    margin-bottom: 8px;
}

.empty-subtitle {
    max-width: 300px;
}

.typing-indicator {
    display: flex;
    justify-content: flex-start;
    margin-bottom: 16px;
}

.typing-bubble {
    background-color: var(--mud-palette-surface);
    border: 1px solid var(--mud-palette-divider);
    border-radius: 12px;
    padding: 12px 16px;
    max-width: 80%;
    display: flex;
    align-items: center;
    gap: 12px;
}

.typing-dots {
    display: flex;
    gap: 4px;
}

.typing-dots span {
    width: 8px;
    height: 8px;
    border-radius: 50%;
    background-color: var(--mud-palette-primary);
    animation: typing 1.4s infinite ease-in-out;
}

.typing-dots span:nth-child(1) {
    animation-delay: -0.32s;
}

.typing-dots span:nth-child(2) {
    animation-delay: -0.16s;
}

@keyframes typing {
    0%, 80%, 100% {
        transform: scale(0.8);
        opacity: 0.5;
    }
    40% {
        transform: scale(1);
        opacity: 1;
    }
}

.typing-text {
    color: var(--mud-palette-text-secondary);
    font-style: italic;
}
```

**Deliverables**:
- Chat messages container with empty state
- Typing indicator for AI response loading
- Message copying functionality
- Responsive message display

**Acceptance Criteria**:
- Empty state displays when no messages present
- Typing indicator shows during AI response generation
- Copy functionality works across browsers
- Messages display in correct chronological order

#### Task 3.5: Create ChatInput Component
**Estimated Time**: 3 hours

**Create ChatInput.razor** (`Components/Chat/ChatInput.razor`):
```razor
@inject IJSRuntime JSRuntime

<div class="chat-input-container">
    <MudPaper Class="chat-input-paper" Elevation="1">
        <div class="input-wrapper">
            <MudTextField @ref="messageInput"
                        @bind-Value="messageText"
                        @onkeypress="HandleKeyPress"
                        Placeholder="Type your message..."
                        Variant="Variant.Outlined"
                        Lines="1"
                        MaxLines="5"
                        FullWidth="true"
                        Disabled="@IsDisabled"
                        Class="message-input"
                        Immediate="true" />
            
            <div class="input-actions">
                <MudTooltip Text="Attach file">
                    <MudIconButton Icon="@Icons.Material.Filled.AttachFile"
                                 Color="Color.Primary"
                                 Size="Size.Medium"
                                 Disabled="@IsDisabled"
                                 OnClick="@(() => OnAttachFile.InvokeAsync())" />
                </MudTooltip>
                
                <MudTooltip Text="Send message">
                    <MudIconButton Icon="@Icons.Material.Filled.Send"
                                 Color="Color.Primary"
                                 Size="Size.Medium"
                                 Disabled="@(IsDisabled || string.IsNullOrWhiteSpace(messageText))"
                                 OnClick="SendMessage" />
                </MudTooltip>
            </div>
        </div>
        
        @if (!string.IsNullOrEmpty(messageText))
        {
            <div class="input-footer">
                <MudText Typo="Typo.caption" Class="character-count">
                    @messageText.Length characters
                </MudText>
                @if (EstimatedTokens > 0)
                {
                    <MudText Typo="Typo.caption" Class="token-count">
                        ~@EstimatedTokens tokens
                    </MudText>
                }
            </div>
        }
    </MudPaper>
</div>

@code {
    [Parameter] public bool IsDisabled { get; set; }
    [Parameter] public EventCallback<string> OnSendMessage { get; set; }
    [Parameter] public EventCallback OnAttachFile { get; set; }

    private MudTextField<string> messageInput = null!;
    private string messageText = string.Empty;

    private int EstimatedTokens => EstimateTokens(messageText);

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await FocusInput();
        }
    }

    private async Task HandleKeyPress(KeyboardEventArgs args)
    {
        if (args.Key == "Enter" && !args.ShiftKey)
        {
            await SendMessage();
        }
    }

    private async Task SendMessage()
    {
        if (IsDisabled || string.IsNullOrWhiteSpace(messageText))
            return;

        var message = messageText.Trim();
        messageText = string.Empty;
        
        await OnSendMessage.InvokeAsync(message);
        await FocusInput();
    }

    public async Task ClearInput()
    {
        messageText = string.Empty;
        StateHasChanged();
        await FocusInput();
    }

    private async Task FocusInput()
    {
        try
        {
            await Task.Delay(100); // Small delay to ensure rendering is complete
            await messageInput.FocusAsync();
        }
        catch (Exception)
        {
            // Ignore focus errors
        }
    }

    private int EstimateTokens(string text)
    {
        if (string.IsNullOrEmpty(text))
            return 0;

        // Simple estimation: ~4 characters per token
        return (int)Math.Ceiling(text.Length / 4.0);
    }
}
```

**Create ChatInput.razor.css**:
```css
.chat-input-container {
    padding: 16px;
    border-top: 1px solid var(--mud-palette-divider);
    background-color: var(--mud-palette-background);
}

.chat-input-paper {
    padding: 16px;
    border-radius: 12px;
}

.input-wrapper {
    display: flex;
    align-items: flex-end;
    gap: 12px;
}

.message-input {
    flex: 1;
}

.input-actions {
    display: flex;
    gap: 8px;
    align-items: center;
}

.input-footer {
    display: flex;
    justify-content: space-between;
    margin-top: 8px;
    padding-top: 8px;
    border-top: 1px solid var(--mud-palette-divider);
}

.character-count,
.token-count {
    color: var(--mud-palette-text-secondary);
    font-size: 0.75rem;
}

.token-count {
    font-weight: 500;
}

/* Multiline input styling */
.message-input .mud-input-root {
    border-radius: 8px;
}

.message-input .mud-input-root.mud-input-root-outlined .mud-input-input {
    padding: 12px 14px;
}

/* Focus states */
.input-wrapper:focus-within .input-actions {
    opacity: 1;
}

.input-actions {
    opacity: 0.7;
    transition: opacity 0.2s;
}

/* Mobile responsiveness */
@media (max-width: 600px) {
    .chat-input-container {
        padding: 12px;
    }
    
    .chat-input-paper {
        padding: 12px;
    }
    
    .input-wrapper {
        gap: 8px;
    }
}
```

**Deliverables**:
- Chat input component with send functionality
- Character and token counting
- File attachment button (placeholder)
- Enter key send support with Shift+Enter for new line

**Acceptance Criteria**:
- Input field accepts multiline text
- Send button disabled when empty or disabled
- Enter key sends message, Shift+Enter creates new line
- Token estimation displays for long messages
- Mobile responsive design works properly

---

### Day 3: Chat Header & Model Selection

#### Task 3.6: Create ChatHeader Component
**Estimated Time**: 3 hours

**Create ChatHeader.razor** (`Components/Chat/ChatHeader.razor`):
```razor
@using SampleBlazorAIChat.Data.Entities
@using SampleBlazorAIChat.Models.Configuration

<div class="chat-header">
    <div class="header-content">
        <div class="conversation-info">
            <MudIcon Icon="@Icons.Material.Filled.Chat" Class="conversation-icon" />
            <div class="conversation-details">
                <MudText Typo="Typo.h6" Class="conversation-title">
                    @(CurrentConversation?.Title ?? "New Conversation")
                </MudText>
                <MudText Typo="Typo.caption" Class="model-info">
                    @GetModelDisplayText()
                </MudText>
            </div>
        </div>
        
        <div class="header-actions">
            <ModelSelector SelectedProvider="@SelectedProvider"
                         SelectedModel="@SelectedModel"
                         OnProviderChanged="@OnProviderChanged"
                         OnModelChanged="@OnModelChanged" />
            
            <MudIconButton Icon="@Icons.Material.Filled.MoreVert"
                         Size="Size.Medium"
                         OnClick="@(() => showOptionsMenu = !showOptionsMenu)" />
        </div>
    </div>
    
    @if (CurrentConversation != null)
    {
        <div class="conversation-stats">
            <MudChip Size="Size.Small" Color="Color.Primary" Variant="Variant.Text">
                @GetMessageCount() messages
            </MudChip>
            <MudChip Size="Size.Small" Color="Color.Secondary" Variant="Variant.Text">
                Created @CurrentConversation.CreatedAt.ToString("MMM dd")
            </MudChip>
            <MudChip Size="Size.Small" Color="Color.Info" Variant="Variant.Text">
                Updated @CurrentConversation.UpdatedAt.ToString("HH:mm")
            </MudChip>
        </div>
    }
</div>

<!-- Options Menu -->
<MudPopover Open="@showOptionsMenu" 
           AnchorOrigin="Origin.BottomRight" 
           TransformOrigin="Origin.TopRight"
           OverflowBehavior="OverflowBehavior.FlipOnOpen">
    <MudPaper Class="options-menu">
        <MudList>
            <MudListItem Icon="@Icons.Material.Filled.Edit" 
                        Text="Rename Conversation"
                        OnClick="@(() => ShowRenameDialog())" />
            <MudListItem Icon="@Icons.Material.Filled.Share" 
                        Text="Export Conversation"
                        OnClick="@(() => ExportConversation())" />
            <MudDivider />
            <MudListItem Icon="@Icons.Material.Filled.Delete" 
                        Text="Delete Conversation"
                        OnClick="@(() => ShowDeleteDialog())"
                        Class="delete-item" />
        </MudList>
    </MudPaper>
</MudPopover>

@code {
    [Parameter] public Conversation? CurrentConversation { get; set; }
    [Parameter] public string SelectedProvider { get; set; } = string.Empty;
    [Parameter] public string SelectedModel { get; set; } = string.Empty;
    [Parameter] public EventCallback<string> OnProviderChanged { get; set; }
    [Parameter] public EventCallback<string> OnModelChanged { get; set; }
    [Parameter] public EventCallback OnConversationRenamed { get; set; }
    [Parameter] public EventCallback OnConversationDeleted { get; set; }

    private bool showOptionsMenu = false;

    private string GetModelDisplayText()
    {
        if (string.IsNullOrEmpty(SelectedProvider) || string.IsNullOrEmpty(SelectedModel))
            return "No model selected";

        return $"{SelectedProvider} • {SelectedModel}";
    }

    private string GetMessageCount()
    {
        return CurrentConversation?.Messages?.Count.ToString() ?? "0";
    }

    private async Task ShowRenameDialog()
    {
        showOptionsMenu = false;
        // Implementation for rename dialog
        await OnConversationRenamed.InvokeAsync();
    }

    private async Task ExportConversation()
    {
        showOptionsMenu = false;
        // Implementation for export functionality
    }

    private async Task ShowDeleteDialog()
    {
        showOptionsMenu = false;
        // Implementation for delete confirmation dialog
        await OnConversationDeleted.InvokeAsync();
    }
}
```

**Create ModelSelector.razor** (`Components/Chat/ModelSelector.razor`):
```razor
@using SampleBlazorAIChat.Models.Configuration

<div class="model-selector">
    <MudSelect @bind-Value="SelectedProvider"
              Label="AI Provider"
              Variant="Variant.Outlined"
              Dense="true"
              Class="provider-select"
              ValueChanged="@((string value) => OnProviderChangedInternal(value))">
        @foreach (var provider in AIProviders.AvailableModels.Keys)
        {
            <MudSelectItem Value="@provider">
                <div class="provider-item">
                    <MudIcon Icon="@GetProviderIcon(provider)" Size="Size.Small" />
                    <span>@provider</span>
                </div>
            </MudSelectItem>
        }
    </MudSelect>
    
    <MudSelect @bind-Value="SelectedModel"
              Label="Model"
              Variant="Variant.Outlined"
              Dense="true"
              Class="model-select"
              ValueChanged="@((string value) => OnModelChanged.InvokeAsync(value))">
        @foreach (var model in GetAvailableModels())
        {
            <MudSelectItem Value="@model">
                <div class="model-item">
                    <span>@model</span>
                    <MudChip Size="Size.Small" 
                           Color="@GetModelTypeColor(model)" 
                           Variant="Variant.Text"
                           Class="model-chip">
                        @GetModelType(model)
                    </MudChip>
                </div>
            </MudSelectItem>
        }
    </MudSelect>
</div>

@code {
    [Parameter] public string SelectedProvider { get; set; } = string.Empty;
    [Parameter] public string SelectedModel { get; set; } = string.Empty;
    [Parameter] public EventCallback<string> OnProviderChanged { get; set; }
    [Parameter] public EventCallback<string> OnModelChanged { get; set; }

    private async Task OnProviderChangedInternal(string provider)
    {
        await OnProviderChanged.InvokeAsync(provider);
        
        // Auto-select first available model for the provider
        var models = GetAvailableModels(provider);
        if (models.Any())
        {
            await OnModelChanged.InvokeAsync(models.First());
        }
    }

    private List<string> GetAvailableModels(string? provider = null)
    {
        var providerKey = provider ?? SelectedProvider;
        return AIProviders.AvailableModels.TryGetValue(providerKey, out var models) 
            ? models 
            : new List<string>();
    }

    private string GetProviderIcon(string provider)
    {
        return provider switch
        {
            "OpenAI" => Icons.Material.Filled.Psychology,
            "Gemini" => Icons.Material.Filled.AutoAwesome,
            _ => Icons.Material.Filled.SmartToy
        };
    }

    private string GetModelType(string model)
    {
        return model switch
        {
            var m when m.Contains("gpt-4") => "GPT-4",
            var m when m.Contains("gpt-3.5") => "GPT-3.5",
            var m when m.Contains("gemini") => "Gemini",
            _ => "AI"
        };
    }

    private Color GetModelTypeColor(string model)
    {
        return model switch
        {
            var m when m.Contains("gpt-4") => Color.Success,
            var m when m.Contains("gpt-3.5") => Color.Primary,
            var m when m.Contains("gemini") => Color.Secondary,
            _ => Color.Default
        };
    }
}
```

**Create ChatHeader.razor.css**:
```css
.chat-header {
    padding: 16px 20px;
    border-bottom: 1px solid var(--mud-palette-divider);
    background-color: var(--mud-palette-surface);
}

.header-content {
    display: flex;
    justify-content: space-between;
    align-items: center;
    margin-bottom: 12px;
}

.conversation-info {
    display: flex;
    align-items: center;
    gap: 12px;
}

.conversation-icon {
    color: var(--mud-palette-primary);
}

.conversation-details {
    display: flex;
    flex-direction: column;
}

.conversation-title {
    margin: 0;
    font-weight: 600;
}

.model-info {
    color: var(--mud-palette-text-secondary);
    margin: 0;
}

.header-actions {
    display: flex;
    align-items: center;
    gap: 12px;
}

.conversation-stats {
    display: flex;
    gap: 8px;
    flex-wrap: wrap;
}

.options-menu {
    min-width: 200px;
    padding: 8px 0;
}

.delete-item {
    color: var(--mud-palette-error);
}

/* Model Selector Styles */
.model-selector {
    display: flex;
    gap: 12px;
    align-items: center;
}

.provider-select,
.model-select {
    min-width: 120px;
}

.provider-item,
.model-item {
    display: flex;
    align-items: center;
    gap: 8px;
    width: 100%;
}

.model-chip {
    margin-left: auto;
    font-size: 0.7rem;
}

/* Mobile responsiveness */
@media (max-width: 768px) {
    .chat-header {
        padding: 12px 16px;
    }
    
    .header-content {
        flex-direction: column;
        align-items: stretch;
        gap: 12px;
    }
    
    .conversation-info {
        justify-content: center;
    }
    
    .header-actions {
        justify-content: center;
    }
    
    .model-selector {
        flex-direction: column;
        gap: 8px;
    }
    
    .provider-select,
    .model-select {
        width: 100%;
        min-width: unset;
    }
    
    .conversation-stats {
        justify-content: center;
    }
}
```

**Deliverables**:
- Chat header with conversation information
- Model selector for switching AI providers and models
- Options menu for conversation management
- Responsive design for mobile devices

**Acceptance Criteria**:
- Header displays current conversation title and model
- Model selector allows switching between providers and models
- Options menu provides access to conversation actions
- Mobile layout adapts properly to smaller screens

#### Task 3.7: Implement Conversation Sidebar
**Estimated Time**: 2 hours

**Create ConversationSidebar.razor** (`Components/Chat/ConversationSidebar.razor`):
```razor
@using SampleBlazorAIChat.Data.Entities
@using SampleBlazorAIChat.Services.Interfaces
@inject IChatService ChatService
@inject ISnackbar Snackbar

<div class="conversation-sidebar">
    <div class="sidebar-header">
        <MudButton Variant="Variant.Filled" 
                  Color="Color.Primary" 
                  FullWidth="true"
                  StartIcon="@Icons.Material.Filled.Add"
                  OnClick="CreateNewConversation">
            New Chat
        </MudButton>
    </div>
    
    <div class="sidebar-search">
        <MudTextField @bind-Value="searchTerm"
                     Placeholder="Search conversations..."
                     Variant="Variant.Outlined"
                     Adornment="Adornment.Start"
                     AdornmentIcon="@Icons.Material.Filled.Search"
                     FullWidth="true"
                     Dense="true"
                     Immediate="true"
                     ValueChanged="@((string value) => FilterConversations())" />
    </div>
    
    <div class="conversation-list">
        @if (isLoading)
        {
            <div class="loading-container">
                <MudProgressCircular Indeterminate="true" Size="Size.Small" />
                <MudText Typo="Typo.caption">Loading conversations...</MudText>
            </div>
        }
        else if (!filteredConversations.Any())
        {
            <div class="empty-state">
                <MudIcon Icon="@Icons.Material.Filled.ChatBubbleOutline" Size="Size.Large" Class="empty-icon" />
                <MudText Typo="Typo.body2">No conversations found</MudText>
            </div>
        }
        else
        {
            @foreach (var conversation in filteredConversations)
            {
                <div class="conversation-item @(selectedConversationId == conversation.Id ? "selected" : "")"
                     @onclick="@(() => SelectConversation(conversation.Id))">
                    <div class="conversation-content">
                        <MudText Typo="Typo.subtitle2" Class="conversation-title">
                            @conversation.Title
                        </MudText>
                        <MudText Typo="Typo.caption" Class="conversation-date">
                            @conversation.UpdatedAt.ToString("MMM dd, HH:mm")
                        </MudText>
                        @if (!string.IsNullOrEmpty(conversation.ModelUsed))
                        {
                            <MudChip Size="Size.Small" 
                                   Color="Color.Primary" 
                                   Variant="Variant.Text"
                                   Class="model-chip">
                                @conversation.ModelUsed
                            </MudChip>
                        }
                    </div>
                    
                    <div class="conversation-actions">
                        <MudIconButton Icon="@Icons.Material.Filled.Delete"
                                     Size="Size.Small"
                                     Color="Color.Error"
                                     OnClick="@((args) => DeleteConversation(conversation.Id, args))"
                                     Title="Delete conversation" />
                    </div>
                </div>
            }
        }
    </div>
</div>

@code {
    [Parameter] public EventCallback<int> OnConversationSelected { get; set; }
    [Parameter] public EventCallback OnNewConversation { get; set; }

    private List<Conversation> conversations = new();
    private List<Conversation> filteredConversations = new();
    private string searchTerm = string.Empty;
    private bool isLoading = true;
    private int selectedConversationId = 0;

    protected override async Task OnInitializedAsync()
    {
        await LoadConversations();
    }

    public async Task RefreshConversations()
    {
        await LoadConversations();
    }

    private async Task LoadConversations()
    {
        try
        {
            isLoading = true;
            StateHasChanged();

            conversations = await ChatService.GetConversationsAsync();
            FilterConversations();
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Error loading conversations: {ex.Message}", Severity.Error);
        }
        finally
        {
            isLoading = false;
            StateHasChanged();
        }
    }

    private void FilterConversations()
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            filteredConversations = conversations.ToList();
        }
        else
        {
            filteredConversations = conversations
                .Where(c => c.Title.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
        StateHasChanged();
    }

    private async Task SelectConversation(int conversationId)
    {
        selectedConversationId = conversationId;
        await OnConversationSelected.InvokeAsync(conversationId);
        StateHasChanged();
    }

    private async Task CreateNewConversation()
    {
        selectedConversationId = 0;
        await OnNewConversation.InvokeAsync();
        await LoadConversations();
    }

    private async Task DeleteConversation(int conversationId, MouseEventArgs args)
    {
        // Prevent event bubbling to conversation selection
        args.StopPropagation();

        try
        {
            await ChatService.DeleteConversationAsync(conversationId);
            await LoadConversations();
            
            if (selectedConversationId == conversationId)
            {
                await CreateNewConversation();
            }
            
            Snackbar.Add("Conversation deleted", Severity.Success);
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Error deleting conversation: {ex.Message}", Severity.Error);
        }
    }
}
```

**Create ConversationSidebar.razor.css**:
```css
.conversation-sidebar {
    height: 100%;
    display: flex;
    flex-direction: column;
    background-color: var(--mud-palette-surface);
    border-right: 1px solid var(--mud-palette-divider);
}

.sidebar-header {
    padding: 16px;
    border-bottom: 1px solid var(--mud-palette-divider);
}

.sidebar-search {
    padding: 16px;
    border-bottom: 1px solid var(--mud-palette-divider);
}

.conversation-list {
    flex: 1;
    overflow-y: auto;
    padding: 8px 0;
}

.conversation-item {
    display: flex;
    align-items: center;
    padding: 12px 16px;
    cursor: pointer;
    border-bottom: 1px solid var(--mud-palette-divider-light);
    transition: background-color 0.2s;
}

.conversation-item:hover {
    background-color: var(--mud-palette-action-hover);
}

.conversation-item.selected {
    background-color: var(--mud-palette-primary-lighten);
    border-right: 3px solid var(--mud-palette-primary);
}

.conversation-content {
    flex: 1;
    min-width: 0;
}

.conversation-title {
    margin: 0 0 4px 0;
    font-weight: 500;
    white-space: nowrap;
    overflow: hidden;
    text-overflow: ellipsis;
}

.conversation-date {
    margin: 0 0 4px 0;
    color: var(--mud-palette-text-secondary);
}

.model-chip {
    font-size: 0.7rem;
}

.conversation-actions {
    opacity: 0;
    transition: opacity 0.2s;
    margin-left: 8px;
}

.conversation-item:hover .conversation-actions {
    opacity: 1;
}

.loading-container {
    display: flex;
    flex-direction: column;
    align-items: center;
    justify-content: center;
    padding: 32px 16px;
    gap: 12px;
}

.empty-state {
    display: flex;
    flex-direction: column;
    align-items: center;
    justify-content: center;
    padding: 32px 16px;
    gap: 12px;
    text-align: center;
}

.empty-icon {
    opacity: 0.4;
    margin-bottom: 8px;
}

/* Mobile responsiveness */
@media (max-width: 960px) {
    .conversation-sidebar {
        display: none;
    }
}

/* Custom scrollbar for conversation list */
.conversation-list::-webkit-scrollbar {
    width: 6px;
}

.conversation-list::-webkit-scrollbar-track {
    background: transparent;
}

.conversation-list::-webkit-scrollbar-thumb {
    background: var(--mud-palette-grey-lighten-2);
    border-radius: 3px;
}

.conversation-list::-webkit-scrollbar-thumb:hover {
    background: var(--mud-palette-grey-lighten-1);
}
```

**Deliverables**:
- Conversation sidebar with search functionality
- New conversation creation button
- Conversation list with selection and deletion
- Loading and empty states

**Acceptance Criteria**:
- Sidebar displays all conversations in chronological order
- Search functionality filters conversations by title
- Conversation selection updates the main chat area
- Delete functionality removes conversations with confirmation
- Loading states display during data operations

---

### Day 4: Integration & Polish

#### Task 3.8: Complete Chat Page Integration
**Estimated Time**: 4 hours

**Update Chat.razor** with all components integrated:
```razor
@page "/chat"
@page "/chat/{ConversationId:int}"
@using SampleBlazorAIChat.Services.Interfaces
@using SampleBlazorAIChat.Data.Entities
@using SampleBlazorAIChat.Models.AI
@inject IChatService ChatService
@inject IJSRuntime JSRuntime
@inject ISnackbar Snackbar
@inject NavigationManager Navigation

<PageTitle>Chat - AI Chatbot</PageTitle>

<div class="chat-layout">
    <!-- Mobile header for conversation switching -->
    <div class="mobile-header">
        <MudIconButton Icon="@Icons.Material.Filled.Menu" 
                      Color="Color.Inherit"
                      OnClick="@(() => showMobileSidebar = true)" />
        <MudText Typo="Typo.h6">@(currentConversation?.Title ?? "AI Chat")</MudText>
        <MudSpacer />
        <MudIconButton Icon="@Icons.Material.Filled.Add" 
                      Color="Color.Primary"
                      OnClick="CreateNewConversation" />
    </div>

    <MudGrid Class="chat-grid">
        <!-- Desktop Sidebar -->
        <MudItem xs="12" md="3" Class="sidebar-container">
            <ConversationSidebar @ref="conversationSidebar" 
                               OnConversationSelected="LoadConversation" 
                               OnNewConversation="CreateNewConversation" />
        </MudItem>

        <!-- Main Chat Area -->
        <MudItem xs="12" md="9" Class="chat-container">
            <MudPaper Class="chat-paper" Elevation="1">
                <!-- Chat Header -->
                <ChatHeader CurrentConversation="@currentConversation" 
                          SelectedProvider="@selectedProvider"
                          SelectedModel="@selectedModel"
                          OnProviderChanged="OnProviderChanged"
                          OnModelChanged="OnModelChanged"
                          OnConversationRenamed="@(() => conversationSidebar?.RefreshConversations())"
                          OnConversationDeleted="HandleConversationDeleted" />

                <!-- Messages Area -->
                <div class="messages-area" @ref="messagesContainer">
                    <ChatMessages Messages="@messages" IsLoading="@isLoading" />
                </div>

                <!-- Chat Input -->
                <ChatInput @ref="chatInput"
                         OnSendMessage="SendMessage"
                         OnAttachFile="HandleFileAttachment"
                         IsDisabled="@(isLoading || currentConversation == null)" />
            </MudPaper>
        </MudItem>
    </MudGrid>
</div>

<!-- Mobile Sidebar Drawer -->
<MudDrawer @bind-Open="showMobileSidebar" 
          Anchor="Anchor.Left" 
          Elevation="2"
          ClipMode="DrawerClipMode.Always"
          Class="mobile-sidebar">
    <div class="mobile-sidebar-header">
        <MudText Typo="Typo.h6">Conversations</MudText>
        <MudIconButton Icon="@Icons.Material.Filled.Close" 
                      OnClick="@(() => showMobileSidebar = false)" />
    </div>
    <ConversationSidebar OnConversationSelected="@((int id) => { LoadConversation(id); showMobileSidebar = false; })"
                        OnNewConversation="@(() => { CreateNewConversation(); showMobileSidebar = false; })" />
</MudDrawer>

@code {
    [Parameter] public int? ConversationId { get; set; }

    // Component references
    private ConversationSidebar? conversationSidebar;
    private ChatInput? chatInput;
    private ElementReference messagesContainer;

    // State
    private Conversation? currentConversation;
    private List<Message> messages = new();
    private bool isLoading = false;
    private bool showMobileSidebar = false;
    
    // AI Configuration
    private string selectedProvider = "OpenAI";
    private string selectedModel = "gpt-3.5-turbo";

    protected override async Task OnInitializedAsync()
    {
        await LoadInitialConversation();
    }

    protected override async Task OnParametersSetAsync()
    {
        if (ConversationId.HasValue && ConversationId != currentConversation?.Id)
        {
            await LoadConversation(ConversationId.Value);
        }
    }

    private async Task LoadInitialConversation()
    {
        if (ConversationId.HasValue)
        {
            await LoadConversation(ConversationId.Value);
        }
        else
        {
            await CreateNewConversation();
        }
    }

    private async Task LoadConversation(int conversationId)
    {
        try
        {
            isLoading = true;
            currentConversation = await ChatService.GetConversationAsync(conversationId);
            
            if (currentConversation != null)
            {
                messages = currentConversation.Messages?.ToList() ?? new List<Message>();
                
                // Update URL if needed
                if (ConversationId != conversationId)
                {
                    Navigation.NavigateTo($"/chat/{conversationId}", replace: true);
                }
                
                StateHasChanged();
                await ScrollToBottom();
            }
            else
            {
                Snackbar.Add("Conversation not found", Severity.Warning);
                await CreateNewConversation();
            }
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Error loading conversation: {ex.Message}", Severity.Error);
            await CreateNewConversation();
        }
        finally
        {
            isLoading = false;
            StateHasChanged();
        }
    }

    private async Task CreateNewConversation()
    {
        try
        {
            currentConversation = await ChatService.CreateConversationAsync();
            messages.Clear();
            
            Navigation.NavigateTo($"/chat/{currentConversation.Id}", replace: true);
            StateHasChanged();
            
            conversationSidebar?.RefreshConversations();
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Error creating conversation: {ex.Message}", Severity.Error);
        }
    }

    private async Task SendMessage(string message)
    {
        if (currentConversation == null || string.IsNullOrWhiteSpace(message))
            return;

        try
        {
            isLoading = true;
            StateHasChanged();

            // Add user message to UI immediately
            var userMessage = new Message
            {
                ConversationId = currentConversation.Id,
                Role = "user",
                Content = message,
                Timestamp = DateTime.UtcNow
            };
            
            messages.Add(userMessage);
            StateHasChanged();
            await ScrollToBottom();

            // Send to AI and get response
            var aiParameters = new AIParameters
            {
                Temperature = 0.7,
                MaxTokens = 4096
            };

            var response = await ChatService.SendMessageAsync(
                currentConversation.Id, 
                message, 
                selectedProvider, 
                selectedModel,
                aiParameters);

            // Add AI response to UI
            var assistantMessage = new Message
            {
                ConversationId = currentConversation.Id,
                Role = "assistant",
                Content = response,
                Timestamp = DateTime.UtcNow
            };
            
            messages.Add(assistantMessage);

            // Update conversation title if it's still "New Conversation"
            if (currentConversation.Title == "New Conversation")
            {
                await ChatService.GenerateTitleAsync(currentConversation.Id);
                currentConversation = await ChatService.GetConversationAsync(currentConversation.Id);
                conversationSidebar?.RefreshConversations();
            }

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
            "OpenAI" => "gpt-3.5-turbo",
            "Gemini" => "gemini-pro",
            _ => selectedModel
        };
        StateHasChanged();
    }

    private void OnModelChanged(string model)
    {
        selectedModel = model;
        StateHasChanged();
    }

    private async Task HandleConversationDeleted()
    {
        await CreateNewConversation();
        conversationSidebar?.RefreshConversations();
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
```

**Update Chat.razor.css** with responsive layout:
```css
.chat-layout {
    height: calc(100vh - 64px);
    background-color: var(--mud-palette-background);
}

.mobile-header {
    display: none;
    align-items: center;
    padding: 12px 16px;
    background-color: var(--mud-palette-surface);
    border-bottom: 1px solid var(--mud-palette-divider);
}

.chat-grid {
    height: 100%;
    margin: 0;
}

.sidebar-container {
    height: 100%;
    padding: 0;
}

.chat-container {
    height: 100%;
    padding: 0;
}

.chat-paper {
    height: 100%;
    display: flex;
    flex-direction: column;
    border-radius: 0;
}

.messages-area {
    flex: 1;
    overflow-y: auto;
    padding: 16px;
    background-color: var(--mud-palette-background-grey);
}

.mobile-sidebar {
    width: 280px;
}

.mobile-sidebar-header {
    display: flex;
    align-items: center;
    justify-content: space-between;
    padding: 16px;
    border-bottom: 1px solid var(--mud-palette-divider);
}

/* Mobile styles */
@media (max-width: 960px) {
    .mobile-header {
        display: flex;
    }
    
    .sidebar-container {
        display: none;
    }
    
    .chat-container {
        width: 100%;
    }
    
    .chat-layout {
        height: calc(100vh - 120px);
    }
}

/* Custom scrollbar */
.messages-area::-webkit-scrollbar {
    width: 8px;
}

.messages-area::-webkit-scrollbar-track {
    background: transparent;
}

.messages-area::-webkit-scrollbar-thumb {
    background: var(--mud-palette-grey-lighten-2);
    border-radius: 4px;
}

.messages-area::-webkit-scrollbar-thumb:hover {
    background: var(--mud-palette-grey-lighten-1);
}

/* Focus and hover states */
.chat-paper:focus-within {
    box-shadow: 0 4px 20px rgba(0,0,0,0.1);
}

/* Animation for message appearance */
@keyframes messageSlideIn {
    from {
        opacity: 0;
        transform: translateY(10px);
    }
    to {
        opacity: 1;
        transform: translateY(0);
    }
}

.message-bubble {
    animation: messageSlideIn 0.3s ease-out;
}
```

**Deliverables**:
- Fully integrated chat page with all components
- Mobile responsive design with drawer sidebar
- Complete conversation flow from creation to messaging
- Error handling and loading states

**Acceptance Criteria**:
- Chat page works seamlessly across desktop and mobile
- All components communicate properly
- Conversation creation, loading, and messaging functional
- Mobile sidebar drawer works correctly
- Error handling provides user feedback

---

### Day 5: Testing & Optimization

#### Task 3.9: Component Testing & Bug Fixes
**Estimated Time**: 3 hours

**Create comprehensive test scenarios**:

1. **Chat Flow Testing**:
   - Create new conversation
   - Send multiple messages
   - Switch between AI providers
   - Test markdown rendering
   - Test code syntax highlighting

2. **Responsive Design Testing**:
   - Test on desktop (1920x1080)
   - Test on tablet (768x1024)
   - Test on mobile (375x667)
   - Test sidebar drawer functionality

3. **Error Handling Testing**:
   - Test with invalid API keys
   - Test network connectivity issues
   - Test very long messages
   - Test special characters in messages

**Create ChatComponentTests.cs**:
```csharp
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MudBlazor.Services;
using SampleBlazorAIChat.Components.Chat;
using SampleBlazorAIChat.Data.Entities;

namespace SampleBlazorAIChat.Tests.Components
{
    [TestClass]
    public class ChatComponentTests : TestContext
    {
        [TestInitialize]
        public void Setup()
        {
            Services.AddMudServices();
        }

        [TestMethod]
        public void MessageBubble_UserMessage_RendersCorrectly()
        {
            // Arrange
            var message = new Message
            {
                Role = "user",
                Content = "Test message",
                Timestamp = DateTime.Now
            };

            // Act
            var component = RenderComponent<MessageBubble>(parameters => parameters
                .Add(p => p.Message, message));

            // Assert
            Assert.IsTrue(component.Markup.Contains("user-message"));
            Assert.IsTrue(component.Markup.Contains("Test message"));
        }

        [TestMethod]
        public void MessageBubble_AssistantMessage_RendersMarkdown()
        {
            // Arrange
            var message = new Message
            {
                Role = "assistant",
                Content = "**Bold text** and `code`",
                Timestamp = DateTime.Now
            };

            // Act
            var component = RenderComponent<MessageBubble>(parameters => parameters
                .Add(p => p.Message, message));

            // Assert
            Assert.IsTrue(component.Markup.Contains("assistant-message"));
            Assert.IsTrue(component.Markup.Contains("<strong>Bold text</strong>"));
            Assert.IsTrue(component.Markup.Contains("<code>code</code>"));
        }
    }
}
```

**Performance optimization checklist**:
- [ ] Optimize message rendering for large conversations
- [ ] Implement virtualization for conversation list if needed
- [ ] Minimize unnecessary re-renders
- [ ] Optimize markdown processing performance
- [ ] Test memory usage with long conversations

**Deliverables**:
- Comprehensive component testing
- Performance optimization implementation
- Bug fixes for identified issues
- Cross-browser compatibility verification

**Acceptance Criteria**:
- All component tests pass
- No memory leaks detected
- Responsive design works across browsers
- Performance meets acceptance criteria

#### Task 3.10: Documentation & Phase Completion
**Estimated Time**: 2 hours

**Update README.md**:
```markdown
# SampleBlazorAIChat

## Project Status
Phase 3 Complete: Chat UI & Messaging implemented.

## Features Implemented
- ✅ Blazor Server application structure
- ✅ MudBlazor UI framework integration  
- ✅ Entity Framework Core with SQLite
- ✅ OpenAI GPT integration
- ✅ Google Gemini integration
- ✅ Chat interface with message bubbles
- ✅ Markdown rendering with syntax highlighting
- ✅ Model selection and switching
- ✅ Conversation management
- ✅ Responsive mobile design
- 🔄 File upload and processing (Phase 4)
- 🔄 Advanced conversation features (Phase 5)

## How to Use
1. Start the application: `dotnet run`
2. Navigate to `/chat`
3. Configure AI provider API keys in settings
4. Start chatting with AI models
5. Switch between OpenAI and Gemini models
6. Create and manage multiple conversations

## Chat Features
- Real-time messaging with AI models
- Markdown rendering for formatted responses
- Code syntax highlighting
- Conversation history and search
- Mobile-responsive design
- Model switching (OpenAI GPT ↔ Google Gemini)
```

**Create PHASE3_COMPLETION.md**:
```markdown
# Phase 3 Completion Report
## Chat UI & Messaging Implementation

### Completed Components
✅ **MessageBubble**: Role-based styling, markdown rendering, copy functionality  
✅ **ChatMessages**: Message display, typing indicator, empty states  
✅ **ChatInput**: Multiline input, send functionality, character/token counting  
✅ **ChatHeader**: Conversation info, model selection, options menu  
✅ **ModelSelector**: Provider/model switching with visual indicators  
✅ **ConversationSidebar**: Conversation list, search, creation, deletion  
✅ **Chat Page**: Full integration with responsive mobile design  

### Technical Achievements
✅ **Markdown Processing**: Full markdown support with syntax highlighting  
✅ **Responsive Design**: Mobile-first approach with drawer navigation  
✅ **Real-time Updates**: Smooth message flow and conversation updates  
✅ **Error Handling**: Comprehensive error management with user feedback  
✅ **Performance**: Optimized rendering and scroll behavior  

### User Experience Features  
✅ **Message Bubbles**: Distinct styling for user vs AI messages  
✅ **Typing Indicators**: Visual feedback during AI response generation  
✅ **Auto-scroll**: Automatic scrolling to latest messages  
✅ **Copy Messages**: Easy copying of AI responses  
✅ **Model Switching**: Seamless switching between AI providers  

### Quality Assurance
✅ **Component Tests**: Unit tests for all major components  
✅ **Integration Tests**: Full chat flow testing  
✅ **Responsive Testing**: Verified across desktop, tablet, mobile  
✅ **Cross-browser**: Tested on Chrome, Firefox, Safari, Edge  
✅ **Performance**: Optimized for smooth user experience  

### Ready for Phase 4
The chat interface is fully functional and ready for file upload integration in Phase 4.
```

**Deliverables**:
- Updated project documentation
- Phase completion report
- Component usage guidelines
- Next phase preparation notes

**Acceptance Criteria**:
- Documentation accurately reflects implemented features
- Usage instructions are clear and complete
- Phase completion documented for future reference
- Ready to proceed to Phase 4

---

## Phase 3 Deliverables Summary

### Completed Items
✅ **Chat Interface**: Complete responsive chat UI with message bubbles  
✅ **Markdown Rendering**: Full markdown support with code syntax highlighting  
✅ **Model Selection**: Dynamic switching between OpenAI and Gemini models  
✅ **Conversation Management**: Sidebar with search, creation, and deletion  
✅ **Mobile Design**: Responsive layout with drawer navigation  
✅ **Real-time Updates**: Smooth message flow and conversation updates  

### Quality Gates Passed
✅ **Functionality**: All chat features working as specified  
✅ **UI/UX**: Professional, intuitive interface design  
✅ **Responsiveness**: Excellent mobile and desktop experience  
✅ **Performance**: Fast rendering and smooth interactions  
✅ **Integration**: Seamless integration with Phase 2 AI services  
✅ **Testing**: Comprehensive component and integration testing  

### Ready for Phase 4
The chat interface is complete and polished, providing an excellent foundation for Phase 4 file upload and processing capabilities.

---

## Next Steps
Proceed to [Phase 4 Project Plan](./Phase4_ProjectPlan.md) for file upload and processing implementation.

**Estimated Start Date**: Beginning of Week 3-4  
**Phase 4 Focus**: File upload, text extraction, and document processing  
**Key Deliverable**: Complete file processing system integrated with chat