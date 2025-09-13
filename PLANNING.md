# Technical Planning Document
## AI Chatbot Application Architecture

### Overview
This document outlines the technical architecture, database design, and implementation strategy for the .NET Core 9 Blazor Server AI Chatbot application.

---

## Technical Architecture

### Application Stack
```
┌─────────────────────────────────────────┐
│           Presentation Layer            │
├─────────────────────────────────────────┤
│     Blazor Server Components (MudBlazor) │
│     - Chat Interface                    │
│     - File Upload                       │
│     - Settings/Configuration            │
│     - Conversation Management           │
└─────────────────────────────────────────┘
                    │
┌─────────────────────────────────────────┐
│            Business Logic Layer         │
├─────────────────────────────────────────┤
│     Services & Managers                 │
│     - ChatService                       │
│     - AIProviderService                 │
│     - ConversationManager               │
│     - FileProcessingService             │
│     - ConfigurationService              │
└─────────────────────────────────────────┘
                    │
┌─────────────────────────────────────────┐
│            Data Access Layer            │
├─────────────────────────────────────────┤
│     Entity Framework Core               │
│     - Repositories                      │
│     - DbContext                         │
│     - Migrations                        │
└─────────────────────────────────────────┘
                    │
┌─────────────────────────────────────────┐
│              Data Layer                 │
├─────────────────────────────────────────┤
│     SQLite Database                     │
│     - Conversations                     │
│     - Messages                          │
│     - Files                            │
│     - Configurations                    │
└─────────────────────────────────────────┘
                    │
┌─────────────────────────────────────────┐
│           External Services             │
├─────────────────────────────────────────┤
│     - OpenAI API                       │
│     - Google Gemini API                │
│     - File System                      │
└─────────────────────────────────────────┘
```

### Project Structure
```
SampleBlazorAIChat/
├── Components/                 # Blazor components
│   ├── Chat/                  # Chat-related components
│   ├── FileUpload/            # File upload components
│   ├── Settings/              # Configuration components
│   └── Shared/                # Reusable components
├── Data/                      # Data layer
│   ├── Entities/              # Database entities
│   ├── Repositories/          # Repository pattern
│   └── ApplicationDbContext.cs
├── Services/                  # Business logic services
│   ├── Interfaces/            # Service contracts
│   ├── AI/                    # AI provider services
│   ├── ChatService.cs
│   ├── ConversationManager.cs
│   └── FileProcessingService.cs
├── Models/                    # DTOs and view models
│   ├── Chat/                  # Chat-related models
│   ├── Configuration/         # Settings models
│   └── FileUpload/            # File models
├── Utilities/                 # Helper classes
├── wwwroot/                   # Static files
├── Program.cs                 # Application startup
└── appsettings.json           # Configuration
```

---

## Database Schema Design

### Entity Relationship Diagram
```
┌─────────────────┐    1:N    ┌─────────────────┐
│   Conversation  │────────────│     Message     │
│                 │            │                 │
│ - Id (PK)       │            │ - Id (PK)       │
│ - Title         │            │ - ConversationId│
│ - CreatedAt     │            │ - Role          │
│ - UpdatedAt     │            │ - Content       │
│ - ModelUsed     │            │ - Timestamp     │
│ - SystemPrompt  │            │ - TokenCount    │
└─────────────────┘            └─────────────────┘
         │                              │
         │ 1:N                         │ 1:N
         │                              │
┌─────────────────┐            ┌─────────────────┐
│      File       │            │  MessageFile    │
│                 │            │                 │
│ - Id (PK)       │            │ - Id (PK)       │
│ - ConversationId│            │ - MessageId     │
│ - FileName      │            │ - FileId        │
│ - FilePath      │            │ - UploadOrder   │
│ - FileSize      │            └─────────────────┘
│ - ContentType   │
│ - ExtractedText │
│ - UploadedAt    │
└─────────────────┘

┌─────────────────┐
│  Configuration  │
│                 │
│ - Id (PK)       │
│ - Key           │
│ - Value         │
│ - IsEncrypted   │
│ - CreatedAt     │
│ - UpdatedAt     │
└─────────────────┘
```

### Entity Definitions

#### Conversation Entity
```csharp
public class Conversation
{
    public int Id { get; set; }
    public string Title { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string ModelUsed { get; set; }
    public string? SystemPrompt { get; set; }
    
    // Navigation properties
    public List<Message> Messages { get; set; } = new();
    public List<File> Files { get; set; } = new();
}
```

#### Message Entity
```csharp
public class Message
{
    public int Id { get; set; }
    public int ConversationId { get; set; }
    public string Role { get; set; } // "user", "assistant", "system"
    public string Content { get; set; }
    public DateTime Timestamp { get; set; }
    public int? TokenCount { get; set; }
    
    // Navigation properties
    public Conversation Conversation { get; set; }
    public List<MessageFile> MessageFiles { get; set; } = new();
}
```

#### File Entity
```csharp
public class File
{
    public int Id { get; set; }
    public int ConversationId { get; set; }
    public string FileName { get; set; }
    public string FilePath { get; set; }
    public long FileSize { get; set; }
    public string ContentType { get; set; }
    public string? ExtractedText { get; set; }
    public DateTime UploadedAt { get; set; }
    
    // Navigation properties
    public Conversation Conversation { get; set; }
    public List<MessageFile> MessageFiles { get; set; } = new();
}
```

---

## Service Layer Design

### Core Services

#### IChatService
```csharp
public interface IChatService
{
    Task<string> SendMessageAsync(int conversationId, string message, string model);
    Task<Conversation> CreateConversationAsync(string? systemPrompt = null);
    Task<List<Conversation>> GetConversationsAsync();
    Task<Conversation> GetConversationAsync(int id);
    Task DeleteConversationAsync(int id);
    Task<string> GenerateTitleAsync(int conversationId);
}
```

#### IAIProviderService (Updated)
```csharp
public interface IAIProviderService
{
    Task<string> SendMessageAsync(List<Message> messages, AIParameters parameters);
    Task<bool> ValidateApiKeyAsync(string apiKey);
    Task<int> EstimateTokensAsync(string text);
    List<string> GetAvailableModels();
    string ProviderName { get; }
}
```

#### IAIProviderFactory
```csharp
public interface IAIProviderFactory
{
    IAIProviderService GetProvider(string providerName);
    List<string> GetAvailableProviders();
    bool IsProviderSupported(string providerName);
}
```

#### IFileProcessingService
```csharp
public interface IFileProcessingService
{
    Task<string> ExtractTextAsync(string filePath, string contentType);
    Task<bool> ValidateFileAsync(string filePath, long maxSize);
    Task<int> EstimateTokensAsync(string text);
    Task<string> SaveFileAsync(Stream fileStream, string fileName, int conversationId);
}
```

### AI Provider Implementation (Updated for Official SDKs)

#### OpenAI Provider Service
```csharp
public class OpenAIProviderService : IAIProviderService
{
    private readonly ChatClient _chatClient;
    private readonly IConfigurationService _configService;
    private readonly ILogger<OpenAIProviderService> _logger;

    // Implementation using official OpenAI .NET SDK
    // - Built-in authentication and error handling
    // - Native support for ChatCompletion API
    // - Automatic retry logic and rate limiting
    // - Type-safe request/response models
}
```

#### Google Gemini Provider Service
```csharp
public class GeminiProviderService : IAIProviderService
{
    private readonly GeminiClient _geminiClient;
    private readonly IConfigurationService _configService;
    private readonly ILogger<GeminiProviderService> _logger;

    // Implementation using dotnet-gemini-sdk
    // - Simplified API calls with built-in client
    // - Native Gemini model support
    // - Automatic request formatting
    // - Built-in error handling and validation
}
```

#### AI Provider Factory
```csharp
public class AIProviderFactory : IAIProviderFactory
{
    private readonly IServiceProvider _serviceProvider;
    private readonly Dictionary<string, Type> _providers;

    // Factory pattern implementation
    // - Dynamic provider resolution through DI
    // - Support for multiple AI providers
    // - Extensible architecture for new providers
}
```

---

## Component Architecture

### Chat Components Hierarchy
```
ChatPage.razor
├── ChatHeader.razor
│   ├── ConversationTitle.razor
│   ├── ModelSelector.razor
│   └── SettingsButton.razor
├── ChatMessages.razor
│   ├── MessageBubble.razor
│   ├── MessageList.razor
│   └── TypingIndicator.razor
├── ChatInput.razor
│   ├── MessageTextBox.razor
│   ├── FileUploadButton.razor
│   └── SendButton.razor
└── ChatSidebar.razor
    ├── ConversationList.razor
    ├── SearchBox.razor
    └── NewChatButton.razor
```

### Key Component Responsibilities

#### ChatPage.razor
- Main chat interface coordination
- State management for current conversation
- Message flow orchestration
- File upload handling

#### ChatMessages.razor
- Message display and rendering
- Markdown processing
- Code syntax highlighting
- Scroll management

#### ConversationList.razor
- Conversation history display
- Search functionality
- Conversation deletion
- Navigation between chats

---

## Configuration & Settings

### Application Settings Structure
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=chatbot.db"
  },
  "AI": {
    "DefaultModel": "gpt-3.5-turbo",
    "MaxTokens": 4096,
    "Temperature": 0.7,
    "TokenLimits": {
      "GPT-3.5-Turbo": 4096,
      "GPT-4": 8192,
      "Gemini-Pro": 32768
    }
  },
  "FileUpload": {
    "MaxFileSize": 10485760,
    "AllowedExtensions": [".txt", ".pdf", ".docx", ".md"],
    "StoragePath": "uploads"
  },
  "UI": {
    "DefaultTheme": "Light",
    "MessagesPerPage": 50,
    "AutoGenerateTitles": true
  }
}
```

### Encrypted Configuration Storage
- API keys stored encrypted in database
- User preferences in local storage
- Sensitive settings protected with Data Protection API

---

## Development Phases & Milestones

### Phase 1: Project Setup & Core Infrastructure (Week 1)
**Deliverables:**
- .NET Core 9 Blazor Server project structure
- MudBlazor integration and basic theming
- Entity Framework Core setup with SQLite
- Database migrations and initial schema
- Basic routing and navigation

**Success Criteria:**
- Application starts and runs without errors
- Database creates and seeds properly
- MudBlazor components render correctly
- Basic navigation between pages works

### Phase 2: AI Service Integration (Week 2)
**Deliverables:**
- OpenAI API integration
- Google Gemini API integration
- Configuration management for API keys
- Basic message sending and receiving
- Error handling and retry logic

**Success Criteria:**
- Successfully send messages to both AI providers
- Proper error handling for API failures
- Configuration system stores and retrieves API keys securely
- Response parsing works correctly

### Phase 3: Chat UI & Messaging (Week 2-3)
**Deliverables:**
- Chat interface with message bubbles
- Real-time message display
- Markdown rendering for AI responses
- Code syntax highlighting
- Basic conversation flow

**Success Criteria:**
- Messages display correctly in chat format
- Markdown renders properly
- Code blocks have syntax highlighting
- UI is responsive and user-friendly

### Phase 4: File Upload & Processing (Week 3-4)
**Deliverables:**
- File upload component
- Text extraction from PDFs and documents
- File content integration with chat context
- Token counting and management
- File storage and retrieval

**Success Criteria:**
- Users can upload supported file types
- Text extraction works for PDFs and documents
- File content appears in chat context properly
- Token limits are respected

### Phase 5: Conversation Management (Week 4-5)
**Deliverables:**
- Conversation persistence
- Conversation list and navigation
- Search functionality
- Auto-generated conversation titles
- Conversation deletion

**Success Criteria:**
- Conversations persist between sessions
- Users can navigate between conversations
- Search finds relevant conversations
- Titles are meaningful and auto-generated

### Phase 6: Polish & Deployment (Week 5-6)
**Deliverables:**
- UI polish and refinements
- Performance optimizations
- Error handling improvements
- Documentation and setup guides
- Testing and quality assurance

**Success Criteria:**
- Application performs well under normal usage
- All error scenarios handled gracefully
- Documentation is complete and accurate
- Ready for user deployment

---

## Technical Dependencies

### NuGet Packages (Updated)
```xml
<PackageReference Include="Microsoft.AspNetCore.Components.Web" Version="9.0.0" />
<PackageReference Include="MudBlazor" Version="8.12.0" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="9.0.9" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="9.0.9" />
<PackageReference Include="Serilog.AspNetCore" Version="9.0.0" />
<PackageReference Include="Serilog.Sinks.File" Version="7.0.0" />
<PackageReference Include="Serilog.Sinks.Console" Version="6.0.0" />

<!-- Official AI SDK Packages -->
<PackageReference Include="OpenAI" Version="2.4.0" />
<PackageReference Include="DotnetGeminiSDK" Version="1.0.0" />

<!-- Data Protection for API Key Encryption -->
<PackageReference Include="Microsoft.AspNetCore.DataProtection" Version="9.0.0" />

<!-- File Processing (Future Phases) -->
<PackageReference Include="Markdig" Version="0.37.0" />
<PackageReference Include="PdfPig" Version="0.1.8" />
<PackageReference Include="DocumentFormat.OpenXml" Version="3.0.2" />
```

### External APIs
- **OpenAI API**: GPT models, token management
- **Google AI API**: Gemini models, content generation
- **File System**: Local storage for uploaded files

### Development Tools
- **Visual Studio 2022**: Primary IDE
- **SQL Server Management Studio**: Database management
- **Postman**: API testing
- **Git**: Version control

---

## Performance Considerations

### Database Optimization
- Proper indexing on frequently queried columns
- Pagination for large conversation lists
- Lazy loading for message collections
- Connection pooling and caching

### Memory Management
- Dispose of HTTP clients properly
- Limit conversation message history in memory
- Stream large file processing
- Implement proper garbage collection

### UI Performance
- Virtual scrolling for large message lists
- Component state optimization
- Minimal re-renders through proper state management
- Lazy loading of conversation details

---

## Security Considerations

### API Key Management
- Encryption at rest using Data Protection API
- No API keys in configuration files
- Secure input forms for API key entry
- Key validation before storage

### File Upload Security
- File type validation and restriction
- Content scanning for malicious files
- Size limits to prevent DoS attacks
- Sandboxed file processing

### Data Protection
- SQL injection prevention through EF Core
- Input validation and sanitization
- XSS protection in Blazor components
- CSRF protection for forms

---

## Testing Strategy

### Unit Testing
- Service layer testing with mocked dependencies
- Repository pattern testing
- Business logic validation
- AI provider service testing

### Integration Testing
- Database integration tests
- API integration tests
- File processing tests
- End-to-end workflow tests

### Performance Testing
- Response time measurements
- Memory usage profiling
- Database query optimization
- Load testing for concurrent usage

---

## Deployment Architecture

### Local Deployment
- Self-contained executable
- SQLite database file
- Configuration through appsettings.json
- File storage in local directory

### Future Scaling Considerations
- Docker containerization
- Azure/AWS cloud deployment
- PostgreSQL/SQL Server migration
- Blob storage for files
- Authentication provider integration