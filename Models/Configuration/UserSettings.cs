namespace SampleBlazorAIChat.Models.Configuration;

public class UserSettings
{
    public string Theme { get; set; } = "Light";
    public string DefaultAIProvider { get; set; } = "OpenAI";
    public string DefaultModel { get; set; } = "gpt-3.5-turbo";
    public double Temperature { get; set; } = 0.7;
    public int MaxTokens { get; set; } = 4096;
    public bool AutoGenerateTitles { get; set; } = true;
    public int MessagesPerPage { get; set; } = 50;
    public bool ShowTokenCounts { get; set; } = false;
    public bool EnableSoundNotifications { get; set; } = false;
    public string Language { get; set; } = "en-US";
}

public class AIProviderSettings
{
    public string OpenAIApiKey { get; set; } = string.Empty;
    public string GeminiApiKey { get; set; } = string.Empty;
    public bool OpenAIEnabled { get; set; } = false;
    public bool GeminiEnabled { get; set; } = false;
}

public class PreferenceCategory
{
    public const string General = "General";
    public const string AI = "AI";
    public const string APIKeys = "APIKeys";
    public const string Display = "Display";
    public const string Advanced = "Advanced";
}

public class PreferenceKeys
{
    // General preferences
    public const string Theme = "Theme";
    public const string Language = "Language";
    public const string AutoGenerateTitles = "AutoGenerateTitles";
    public const string EnableSoundNotifications = "EnableSoundNotifications";

    // AI preferences
    public const string DefaultAIProvider = "DefaultAIProvider";
    public const string DefaultModel = "DefaultModel";
    public const string Temperature = "Temperature";
    public const string MaxTokens = "MaxTokens";

    // Display preferences
    public const string MessagesPerPage = "MessagesPerPage";
    public const string ShowTokenCounts = "ShowTokenCounts";

    // API Keys (encrypted)
    public const string OpenAIApiKey = "OpenAIApiKey";
    public const string GeminiApiKey = "GeminiApiKey";

    // Provider enabled status
    public const string OpenAIEnabled = "OpenAIEnabled";
    public const string GeminiEnabled = "GeminiEnabled";
}