using SampleBlazorAIChat.Models.Configuration;

namespace SampleBlazorAIChat.Services.Interfaces;

public interface IUserPreferenceService
{
    Task<UserSettings> GetUserSettingsAsync();
    Task<AIProviderSettings> GetAIProviderSettingsAsync();
    Task SetPreferenceAsync(string key, string value, string category = PreferenceCategory.General, bool encrypt = false);
    Task<string> GetPreferenceAsync(string key, string defaultValue = "");
    Task<T> GetPreferenceAsync<T>(string key, T defaultValue = default!);
    Task SetUserSettingsAsync(UserSettings settings);
    Task SetAIProviderSettingsAsync(AIProviderSettings settings);
    Task<bool> ValidateApiKeyAsync(string provider, string apiKey);
    Task ResetToDefaultsAsync();
    Task<Dictionary<string, string>> GetAllPreferencesAsync(string category = "");
}