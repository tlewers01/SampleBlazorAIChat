namespace SampleBlazorAIChat.Models.Configuration;

public static class AIProviders
{
    public const string OpenAI = "OpenAI";
    public const string Gemini = "Gemini";

    public static readonly Dictionary<string, List<string>> AvailableModels = new()
    {
        [OpenAI] = new List<string>
        {
            "gpt-4",
            "gpt-4-turbo-preview",
            "gpt-3.5-turbo",
            "gpt-3.5-turbo-16k"
        },
        [Gemini] = new List<string>
        {
            "gemini-pro",
            "gemini-pro-vision"
        }
    };
}

public static class ConfigurationKeys
{
    public const string OpenAIApiKey = "OpenAI_ApiKey";
    public const string GeminiApiKey = "Gemini_ApiKey";
    public const string DefaultModel = "DefaultModel";
    public const string DefaultProvider = "DefaultProvider";
    public const string DefaultTemperature = "DefaultTemperature";
    public const string DefaultMaxTokens = "DefaultMaxTokens";
}