# Claude AI Assistant Instructions
## SampleBlazorAIChat Project

### Project Overview
This is a .NET Core 9 Blazor Server application for AI chatbot functionality with OpenAI GPT and Google Gemini integration. The application uses MudBlazor for UI components, Entity Framework Core with SQLite for data persistence, and follows clean architecture principles.

---

## Development Standards & Conventions

### Code Style & Structure
- **Namespace**: Follow `SampleBlazorAIChat.[Layer].[Feature]` pattern
- **File Organization**: Group related files in feature folders
- **Naming Conventions**: 
  - PascalCase for classes, methods, properties
  - camelCase for local variables and parameters
  - Meaningful, descriptive names over brevity

### Blazor Component Guidelines
- **Component Structure**: Use code-behind files (`.razor.cs`) for complex logic
- **CSS Isolation**: Each component should have its own `.razor.css` file for styles
- **Parameter Validation**: Always validate component parameters
- **State Management**: Use proper state container patterns for shared state

### Entity Framework & Data Layer
- **Repository Pattern**: Implement repository interfaces for data access
- **Async Operations**: All database operations must be asynchronous
- **Migrations**: Create migrations for all schema changes
- **Entity Configuration**: Use Fluent API for complex entity configurations

### Service Layer Architecture
- **Dependency Injection**: Register all services in Program.cs
- **Interface Segregation**: Create focused, single-purpose interfaces
- **Error Handling**: Implement comprehensive exception handling
- **Logging**: Use Serilog with file and console sinks for structured logging

---

## Project-Specific Implementation Patterns

### AI Provider Integration
```csharp
// Service implementation pattern
public class OpenAIService : IAIProviderService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OpenAIService> _logger;
    private readonly IConfiguration _configuration;
    
    // Always include proper error handling and logging
    public async Task<string> SendMessageAsync(string model, List<Message> messages, AIParameters parameters)
    {
        try
        {
            // Implementation with proper exception handling
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send message to OpenAI");
            throw;
        }
    }
}
```

### Database Entity Patterns
```csharp
// Entity configuration pattern
public class Conversation
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public List<Message> Messages { get; set; } = new();
    public List<File> Files { get; set; } = new();
}

// Always configure relationships in DbContext
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Conversation>()
        .HasMany(c => c.Messages)
        .WithOne(m => m.Conversation)
        .HasForeignKey(m => m.ConversationId);
}
```

### Component State Management
```razor
@* Use proper state management patterns *@
@inject IChatService ChatService
@inject ISnackbar Snackbar

@code {
    [Parameter] public int ConversationId { get; set; }
    
    private List<Message> _messages = new();
    private bool _isLoading = false;
    
    protected override async Task OnInitializedAsync()
    {
        await LoadMessagesAsync();
    }
    
    private async Task LoadMessagesAsync()
    {
        try
        {
            _isLoading = true;
            StateHasChanged();
            
            _messages = await ChatService.GetMessagesAsync(ConversationId);
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Error loading messages: {ex.Message}", Severity.Error);
        }
        finally
        {
            _isLoading = false;
            StateHasChanged();
        }
    }
}
```

---

## MudBlazor Implementation Guidelines

### Component Usage Patterns
```razor
@* Always use MudBlazor components consistently *@
<MudContainer MaxWidth="MaxWidth.Large">
    <MudPaper Class="pa-4">
        <MudTextField @bind-Value="messageText" 
                      Label="Type your message"
                      Variant="Variant.Outlined"
                      FullWidth="true"
                      Multiline="true"
                      Rows="3" />
        
        <MudButton Variant="Variant.Filled" 
                   Color="Color.Primary"
                   StartIcon="@Icons.Material.Filled.Send"
                   OnClick="SendMessageAsync"
                   Disabled="@_isLoading">
            Send Message
        </MudButton>
    </MudPaper>
</MudContainer>
```

### Theme and Styling
- Use MudBlazor's built-in theme system
- Implement dark/light mode toggle
- Follow Material Design principles
- Use CSS isolation for component-specific styles

---

## Security Implementation Requirements

### API Key Management
```csharp
// Never store API keys in plain text
public class ConfigurationService : IConfigurationService
{
    private readonly IDataProtector _protector;
    
    public async Task<string> GetApiKeyAsync(string provider)
    {
        var encryptedKey = await GetEncryptedValueAsync($"{provider}_ApiKey");
        return _protector.Unprotect(encryptedKey);
    }
    
    public async Task SetApiKeyAsync(string provider, string apiKey)
    {
        var encryptedKey = _protector.Protect(apiKey);
        await SetEncryptedValueAsync($"{provider}_ApiKey", encryptedKey);
    }
}
```

### Input Validation
```csharp
// Always validate user inputs
public class ChatService : IChatService
{
    public async Task<string> SendMessageAsync(int conversationId, string message, string model)
    {
        // Validate inputs
        if (conversationId <= 0)
            throw new ArgumentException("Invalid conversation ID", nameof(conversationId));
        
        if (string.IsNullOrWhiteSpace(message))
            throw new ArgumentException("Message cannot be empty", nameof(message));
        
        if (string.IsNullOrWhiteSpace(model))
            throw new ArgumentException("Model must be specified", nameof(model));
        
        // Continue with implementation
    }
}
```

---

## File Processing Guidelines

### File Upload Implementation
```csharp
public class FileProcessingService : IFileProcessingService
{
    public async Task<string> ProcessFileAsync(IBrowserFile file, int conversationId)
    {
        // Validate file type and size
        var allowedTypes = new[] { "text/plain", "application/pdf", "application/vnd.openxmlformats-officedocument.wordprocessingml.document" };
        
        if (!allowedTypes.Contains(file.ContentType))
            throw new InvalidOperationException($"File type {file.ContentType} is not supported");
        
        if (file.Size > 10 * 1024 * 1024) // 10MB
            throw new InvalidOperationException("File size exceeds maximum limit");
        
        // Process and extract text
        var extractedText = await ExtractTextFromFileAsync(file);
        
        // Save file record to database
        await SaveFileRecordAsync(file, conversationId, extractedText);
        
        return extractedText;
    }
}
```

---

## Error Handling & Logging Patterns

### Serilog Configuration
```csharp
// Program.cs - Configure Serilog
using Serilog;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/app-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();
```

### Exception Handling
```csharp
public class ChatService : IChatService
{
    private readonly ILogger<ChatService> _logger;
    
    public async Task<string> SendMessageAsync(int conversationId, string message, string model)
    {
        try
        {
            _logger.LogInformation("Sending message for conversation {ConversationId} using model {Model}", 
                                 conversationId, model);
            
            // Implementation
            
            _logger.LogInformation("Message sent successfully for conversation {ConversationId}", conversationId);
            return response;
        }
        catch (HttpRequestException httpEx)
        {
            _logger.LogError(httpEx, "HTTP error sending message to AI provider for conversation {ConversationId}", conversationId);
            throw new AIProviderException("Failed to communicate with AI service", httpEx);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error sending message for conversation {ConversationId}", conversationId);
            throw;
        }
    }
}
```

### UI Error Display
```razor
@if (!string.IsNullOrEmpty(_errorMessage))
{
    <MudAlert Severity="Severity.Error" 
              ShowCloseIcon="true" 
              CloseIconClicked="() => _errorMessage = string.Empty">
        @_errorMessage
    </MudAlert>
}
```

---

## Testing Guidelines

### Testing Framework & Standards
- **Framework**: xUnit for all unit and integration tests
- **Mocking**: Moq for service mocking
- **Coverage**: Minimum 80% for service layer
- **Naming**: Descriptive test method names using Given_When_Then pattern

### Unit Test Structure
```csharp
public class ChatServiceTests
{
    private readonly Mock<ILogger<ChatService>> _mockLogger;
    private readonly Mock<IAIProviderService> _mockAIProvider;
    private readonly ChatService _chatService;
    
    public ChatServiceTests()
    {
        _mockLogger = new Mock<ILogger<ChatService>>();
        _mockAIProvider = new Mock<IAIProviderService>();
        _chatService = new ChatService(_mockLogger.Object, _mockAIProvider.Object);
    }
    
    [Fact]
    public async Task SendMessageAsync_GivenValidInput_WhenCalled_ThenReturnsResponse()
    {
        // Arrange
        var conversationId = 1;
        var message = "Test message";
        var model = "gpt-3.5-turbo";
        var expectedResponse = "Test response";
        
        _mockAIProvider.Setup(x => x.SendMessageAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<List<Message>>(), It.IsAny<AIParameters>()))
                      .ReturnsAsync(expectedResponse);
        
        // Act
        var result = await _chatService.SendMessageAsync(conversationId, message, model);
        
        // Assert
        result.Should().Be(expectedResponse);
    }
}
```

---

## Performance Optimization Guidelines

### Database Queries
- Use Include() for eager loading when needed
- Implement pagination for large result sets
- Use AsNoTracking() for read-only queries
- Create proper indexes for frequently queried columns

### Component Performance
- Use @key directives for list rendering
- Implement ShouldRender() when necessary
- Minimize StateHasChanged() calls
- Use virtualization for large lists

### Memory Management
- Dispose of disposable resources properly
- Use weak references for event handlers
- Implement proper cleanup in components
- Monitor memory usage in file processing

---

## Deployment & Configuration

### Environment Configuration

#### Development (appsettings.Development.json)
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=chatbot.db"
  },
  "Serilog": {
    "MinimumLevel": {
      "Default": "Debug",
      "Override": {
        "Microsoft": "Warning",
        "System": "Warning"
      }
    }
  },
  "AI": {
    "DefaultModel": "gpt-3.5-turbo",
    "MaxTokens": 4096,
    "Temperature": 0.7
  },
  "FileUpload": {
    "MaxFileSize": 10485760,
    "AllowedExtensions": [".txt", ".pdf", ".docx", ".md"],
    "StoragePath": "uploads"
  }
}
```

#### Production (appsettings.Production.json)
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=SampleBlazorAIChat;Trusted_Connection=true;MultipleActiveResultSets=true"
  },
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "System": "Warning"
      }
    }
  },
  "AI": {
    "DefaultModel": "gpt-3.5-turbo",
    "MaxTokens": 4096,
    "Temperature": 0.7
  },
  "FileUpload": {
    "MaxFileSize": 10485760,
    "AllowedExtensions": [".txt", ".pdf", ".docx", ".md"],
    "StoragePath": "uploads"
  }
}
```

### Startup Configuration
```csharp
using Serilog;

public class Program
{
    public static void Main(string[] args)
    {
        // Configure Serilog
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.Console()
            .WriteTo.File("logs/app-.txt", rollingInterval: RollingInterval.Day)
            .CreateLogger();

        try
        {
            var builder = WebApplication.CreateBuilder(args);
            builder.Host.UseSerilog();
            
            // Add services
            builder.Services.AddRazorPages();
            builder.Services.AddServerSideBlazor();
            builder.Services.AddMudServices();
            
            // Configure Entity Framework - Development vs Production
            if (builder.Environment.IsDevelopment())
            {
                builder.Services.AddDbContext<ApplicationDbContext>(options =>
                    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));
            }
            else
            {
                builder.Services.AddDbContext<ApplicationDbContext>(options =>
                    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
            }
            
            // Register application services
            builder.Services.AddScoped<IChatService, ChatService>();
            builder.Services.AddScoped<IAIProviderService, OpenAIService>();
            builder.Services.AddScoped<IFileProcessingService, FileProcessingService>();
            
            var app = builder.Build();
            
            // Configure pipeline
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error");
                app.UseHsts();
            }
            
            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseRouting();
            
            app.MapRazorPages();
            app.MapBlazorHub();
            app.MapFallbackToPage("/_Host");
            
            Log.Information("Starting SampleBlazorAIChat application");
            app.Run();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Application terminated unexpectedly");
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
}
```

---

## Code Review & Quality Standards

### Pre-Commit Checklist
- [ ] All new code has appropriate unit tests
- [ ] No hardcoded strings or magic numbers
- [ ] Proper error handling implemented
- [ ] Logging added for important operations
- [ ] Security considerations addressed
- [ ] Performance implications considered
- [ ] Documentation updated if needed

### Code Quality Metrics
- **Test Coverage**: Minimum 80% for service layer
- **Complexity**: Keep cyclomatic complexity under 10
- **Dependencies**: Minimize external dependencies
- **Documentation**: All public APIs documented

---

## Migration & Upgrade Paths

### Database Migrations
```bash
# Create new migration
dotnet ef migrations add MigrationName

# Update database
dotnet ef database update

# Generate SQL script
dotnet ef migrations script
```

### Future Enhancements Planning
- Multi-user authentication integration points
- Cloud storage migration paths
- Performance monitoring implementation
- Advanced AI features integration

---

## Troubleshooting Common Issues

### Database Connection Issues
- Verify SQLite file permissions
- Check connection string format
- Ensure database directory exists

### AI Provider API Issues
- Validate API key format and permissions
- Check rate limiting and quotas
- Implement proper retry logic

### File Upload Problems
- Verify file size limits
- Check supported file types
- Ensure proper file cleanup

### Performance Issues
- Monitor database query performance
- Check memory usage patterns
- Optimize component rendering

---

## Project-Specific Commands

### Development Commands
```bash
# Run the application
dotnet run

# Run tests
dotnet test

# Create database migration
dotnet ef migrations add [MigrationName]

# Update database
dotnet ef database update

# Install/Update MudBlazor
dotnet add package MudBlazor
```

### Build and Deployment
```bash
# Build for production
dotnet build --configuration Release

# Publish application
dotnet publish --configuration Release --output ./publish

# Run published application
dotnet SampleBlazorAIChat.dll
```

This document should be referenced for all development work on the SampleBlazorAIChat project to ensure consistency, quality, and maintainability.