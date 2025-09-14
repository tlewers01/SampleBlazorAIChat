using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using SampleBlazorAIChat.Data;
using SampleBlazorAIChat.Data.Entities;
using SampleBlazorAIChat.Models.Configuration;
using SampleBlazorAIChat.Services.Interfaces;
using System.Text.Json;

namespace SampleBlazorAIChat.Services;

public class UserPreferenceService : IUserPreferenceService
{
    private readonly ApplicationDbContext _context;
    private readonly IDataProtector _dataProtector;
    private readonly IAIProviderFactory _aiProviderFactory;
    private readonly ILogger<UserPreferenceService> _logger;

    public UserPreferenceService(
        ApplicationDbContext context,
        IDataProtectionProvider dataProtectionProvider,
        IAIProviderFactory aiProviderFactory,
        ILogger<UserPreferenceService> logger)
    {
        _context = context;
        _dataProtector = dataProtectionProvider.CreateProtector("UserPreferences");
        _aiProviderFactory = aiProviderFactory;
        _logger = logger;
    }

    public async Task<UserSettings> GetUserSettingsAsync()
    {
        try
        {
            var settings = new UserSettings();

            var preferences = await _context.UserPreferences
                .Where(p => p.Category == PreferenceCategory.General ||
                           p.Category == PreferenceCategory.AI ||
                           p.Category == PreferenceCategory.Display)
                .ToDictionaryAsync(p => p.Key, p => p.Value);

            if (preferences.TryGetValue(PreferenceKeys.Theme, out var theme))
                settings.Theme = theme;

            if (preferences.TryGetValue(PreferenceKeys.DefaultAIProvider, out var provider))
                settings.DefaultAIProvider = provider;

            if (preferences.TryGetValue(PreferenceKeys.DefaultModel, out var model))
                settings.DefaultModel = model;

            if (preferences.TryGetValue(PreferenceKeys.Temperature, out var temp) && double.TryParse(temp, out var temperature))
                settings.Temperature = temperature;

            if (preferences.TryGetValue(PreferenceKeys.MaxTokens, out var tokens) && int.TryParse(tokens, out var maxTokens))
                settings.MaxTokens = maxTokens;

            if (preferences.TryGetValue(PreferenceKeys.AutoGenerateTitles, out var autoTitles) && bool.TryParse(autoTitles, out var autoGen))
                settings.AutoGenerateTitles = autoGen;

            if (preferences.TryGetValue(PreferenceKeys.MessagesPerPage, out var messages) && int.TryParse(messages, out var messagesPerPage))
                settings.MessagesPerPage = messagesPerPage;

            if (preferences.TryGetValue(PreferenceKeys.ShowTokenCounts, out var showTokens) && bool.TryParse(showTokens, out var showCounts))
                settings.ShowTokenCounts = showCounts;

            if (preferences.TryGetValue(PreferenceKeys.EnableSoundNotifications, out var sound) && bool.TryParse(sound, out var enableSound))
                settings.EnableSoundNotifications = enableSound;

            if (preferences.TryGetValue(PreferenceKeys.Language, out var language))
                settings.Language = language;

            return settings;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get user settings");
            return new UserSettings();
        }
    }

    public async Task<AIProviderSettings> GetAIProviderSettingsAsync()
    {
        try
        {
            var settings = new AIProviderSettings();

            var apiKeyPrefs = await _context.UserPreferences
                .Where(p => p.Category == PreferenceCategory.APIKeys)
                .ToDictionaryAsync(p => p.Key, p => p);

            if (apiKeyPrefs.TryGetValue(PreferenceKeys.OpenAIApiKey, out var openAIPref) && !string.IsNullOrEmpty(openAIPref.Value))
            {
                if (openAIPref.IsEncrypted)
                {
                    try
                    {
                        settings.OpenAIApiKey = _dataProtector.Unprotect(openAIPref.Value);
                    }
                    catch (System.Security.Cryptography.CryptographicException ex)
                    {
                        _logger.LogWarning(ex, "Failed to decrypt OpenAI API key - DataProtection keys may have changed. User will need to re-enter the key.");
                        settings.OpenAIApiKey = string.Empty;
                    }
                }
                else
                {
                    settings.OpenAIApiKey = openAIPref.Value;
                }
            }

            if (apiKeyPrefs.TryGetValue(PreferenceKeys.GeminiApiKey, out var geminiPref) && !string.IsNullOrEmpty(geminiPref.Value))
            {
                if (geminiPref.IsEncrypted)
                {
                    try
                    {
                        settings.GeminiApiKey = _dataProtector.Unprotect(geminiPref.Value);
                    }
                    catch (System.Security.Cryptography.CryptographicException ex)
                    {
                        _logger.LogWarning(ex, "Failed to decrypt Gemini API key - DataProtection keys may have changed. User will need to re-enter the key.");
                        settings.GeminiApiKey = string.Empty;
                    }
                }
                else
                {
                    settings.GeminiApiKey = geminiPref.Value;
                }
            }

            settings.OpenAIEnabled = await GetPreferenceAsync<bool>(PreferenceKeys.OpenAIEnabled, false);
            settings.GeminiEnabled = await GetPreferenceAsync<bool>(PreferenceKeys.GeminiEnabled, false);

            return settings;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get AI provider settings");
            return new AIProviderSettings();
        }
    }

    public async Task SetPreferenceAsync(string key, string value, string category = PreferenceCategory.General, bool encrypt = false)
    {
        try
        {
            var preference = await _context.UserPreferences
                .FirstOrDefaultAsync(p => p.Key == key);

            var valueToStore = encrypt ? _dataProtector.Protect(value) : value;

            if (preference == null)
            {
                preference = new UserPreference
                {
                    Key = key,
                    Value = valueToStore,
                    Category = category,
                    IsEncrypted = encrypt,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                _context.UserPreferences.Add(preference);
            }
            else
            {
                preference.Value = valueToStore;
                preference.Category = category;
                preference.IsEncrypted = encrypt;
                preference.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
            _logger.LogInformation("Updated preference {Key} in category {Category}", key, category);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to set preference {Key}", key);
            throw;
        }
    }

    public async Task<string> GetPreferenceAsync(string key, string defaultValue = "")
    {
        try
        {
            var preference = await _context.UserPreferences
                .FirstOrDefaultAsync(p => p.Key == key);

            if (preference == null)
                return defaultValue;

            if (preference.IsEncrypted)
            {
                try
                {
                    return _dataProtector.Unprotect(preference.Value);
                }
                catch (System.Security.Cryptography.CryptographicException ex)
                {
                    _logger.LogWarning(ex, "Failed to decrypt preference {Key} - DataProtection keys may have changed. Returning default value.", key);
                    return defaultValue;
                }
            }
            else
            {
                return preference.Value;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get preference {Key}", key);
            return defaultValue;
        }
    }

    public async Task<T> GetPreferenceAsync<T>(string key, T defaultValue = default!)
    {
        try
        {
            var stringValue = await GetPreferenceAsync(key, "");
            if (string.IsNullOrEmpty(stringValue))
                return defaultValue;

            if (typeof(T) == typeof(string))
                return (T)(object)stringValue;

            if (typeof(T) == typeof(bool))
                return bool.TryParse(stringValue, out var boolValue) ? (T)(object)boolValue : defaultValue;

            if (typeof(T) == typeof(int))
                return int.TryParse(stringValue, out var intValue) ? (T)(object)intValue : defaultValue;

            if (typeof(T) == typeof(double))
                return double.TryParse(stringValue, out var doubleValue) ? (T)(object)doubleValue : defaultValue;

            return JsonSerializer.Deserialize<T>(stringValue) ?? defaultValue;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get preference {Key} as type {Type}", key, typeof(T).Name);
            return defaultValue;
        }
    }

    public async Task SetUserSettingsAsync(UserSettings settings)
    {
        try
        {
            await SetPreferenceAsync(PreferenceKeys.Theme, settings.Theme, PreferenceCategory.General);
            await SetPreferenceAsync(PreferenceKeys.DefaultAIProvider, settings.DefaultAIProvider, PreferenceCategory.AI);
            await SetPreferenceAsync(PreferenceKeys.DefaultModel, settings.DefaultModel, PreferenceCategory.AI);
            await SetPreferenceAsync(PreferenceKeys.Temperature, settings.Temperature.ToString(), PreferenceCategory.AI);
            await SetPreferenceAsync(PreferenceKeys.MaxTokens, settings.MaxTokens.ToString(), PreferenceCategory.AI);
            await SetPreferenceAsync(PreferenceKeys.AutoGenerateTitles, settings.AutoGenerateTitles.ToString(), PreferenceCategory.General);
            await SetPreferenceAsync(PreferenceKeys.MessagesPerPage, settings.MessagesPerPage.ToString(), PreferenceCategory.Display);
            await SetPreferenceAsync(PreferenceKeys.ShowTokenCounts, settings.ShowTokenCounts.ToString(), PreferenceCategory.Display);
            await SetPreferenceAsync(PreferenceKeys.EnableSoundNotifications, settings.EnableSoundNotifications.ToString(), PreferenceCategory.General);
            await SetPreferenceAsync(PreferenceKeys.Language, settings.Language, PreferenceCategory.General);

            _logger.LogInformation("Updated user settings");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to set user settings");
            throw;
        }
    }

    public async Task SetAIProviderSettingsAsync(AIProviderSettings settings)
    {
        _logger.LogInformation("Starting to save AI provider settings");

        try
        {
            if (!string.IsNullOrEmpty(settings.OpenAIApiKey))
            {
                _logger.LogInformation("Saving OpenAI API key (encrypted) to preferences");
                await SetPreferenceAsync(PreferenceKeys.OpenAIApiKey, settings.OpenAIApiKey, PreferenceCategory.APIKeys, encrypt: true);
                _logger.LogInformation("Successfully saved OpenAI API key");
            }
            else
            {
                _logger.LogInformation("OpenAI API key is empty, skipping save");
            }

            if (!string.IsNullOrEmpty(settings.GeminiApiKey))
            {
                _logger.LogInformation("Saving Gemini API key (encrypted) to preferences");
                await SetPreferenceAsync(PreferenceKeys.GeminiApiKey, settings.GeminiApiKey, PreferenceCategory.APIKeys, encrypt: true);
                _logger.LogInformation("Successfully saved Gemini API key");
            }
            else
            {
                _logger.LogInformation("Gemini API key is empty, skipping save");
            }

            _logger.LogInformation("Saving OpenAI enabled status: {OpenAIEnabled}", settings.OpenAIEnabled);
            await SetPreferenceAsync(PreferenceKeys.OpenAIEnabled, settings.OpenAIEnabled.ToString(), PreferenceCategory.AI);

            _logger.LogInformation("Saving Gemini enabled status: {GeminiEnabled}", settings.GeminiEnabled);
            await SetPreferenceAsync(PreferenceKeys.GeminiEnabled, settings.GeminiEnabled.ToString(), PreferenceCategory.AI);

            _logger.LogInformation("Successfully updated all AI provider settings");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to set AI provider settings: {ErrorMessage}", ex.Message);
            throw;
        }
    }

    public async Task<bool> ValidateApiKeyAsync(string provider, string apiKey)
    {
        _logger.LogInformation("Starting API key validation for provider: {Provider}", provider);

        try
        {
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                _logger.LogWarning("API key validation failed for {Provider}: Key is null or whitespace", provider);
                return false;
            }

            _logger.LogInformation("Checking if provider {Provider} is supported", provider);
            if (!_aiProviderFactory.IsProviderSupported(provider))
            {
                _logger.LogWarning("API key validation failed for {Provider}: Provider not supported", provider);
                return false;
            }

            _logger.LogInformation("Getting provider service for {Provider}", provider);
            var providerService = _aiProviderFactory.GetProvider(provider);

            if (providerService == null)
            {
                _logger.LogError("Failed to get provider service for {Provider}: Service is null", provider);
                return false;
            }

            _logger.LogInformation("Calling ValidateApiKeyAsync on {Provider} service", provider);
            var isValid = await providerService.ValidateApiKeyAsync(apiKey);
            _logger.LogInformation("API key validation completed for {Provider}. Result: {IsValid}", provider, isValid);

            return isValid;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception during API key validation for provider {Provider}: {ErrorMessage}",
                provider, ex.Message);
            return false;
        }
    }

    public async Task ResetToDefaultsAsync()
    {
        try
        {
            var preferences = await _context.UserPreferences.ToListAsync();
            _context.UserPreferences.RemoveRange(preferences);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Reset all preferences to defaults");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to reset preferences to defaults");
            throw;
        }
    }

    public async Task<Dictionary<string, string>> GetAllPreferencesAsync(string category = "")
    {
        try
        {
            var query = _context.UserPreferences.AsQueryable();

            if (!string.IsNullOrEmpty(category))
                query = query.Where(p => p.Category == category);

            var preferences = new Dictionary<string, string>();
            var allPrefs = await query.ToListAsync();

            foreach (var pref in allPrefs)
            {
                try
                {
                    var value = pref.IsEncrypted ? _dataProtector.Unprotect(pref.Value) : pref.Value;
                    preferences[pref.Key] = value;
                }
                catch (System.Security.Cryptography.CryptographicException ex)
                {
                    _logger.LogWarning(ex, "Failed to decrypt preference {Key} - DataProtection keys may have changed. Skipping this preference.", pref.Key);
                    // Skip this preference rather than including it with bad data
                }
            }

            return preferences;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get all preferences for category {Category}", category);
            return new Dictionary<string, string>();
        }
    }
}