using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using MudBlazor;
using SampleBlazorAIChat.Models.Configuration;
using SampleBlazorAIChat.Services.Interfaces;
using System.Text.Json;

namespace SampleBlazorAIChat.Components.Pages;

public partial class Settings : ComponentBase
{
    private UserSettings userSettings = new();
    private AIProviderSettings aiProviderSettings = new();
    private string tempOpenAIKey = string.Empty;
    private string tempGeminiKey = string.Empty;
    private bool isLoading = true;
    private bool isSaving = false;
    private bool isValidatingKey = false;
    private string currentValidatingProvider = string.Empty;

    protected override async Task OnInitializedAsync()
    {
        await LoadSettings();
    }

    private async Task LoadSettings()
    {
        try
        {
            isLoading = true;
            StateHasChanged();

            userSettings = await UserPreferenceService.GetUserSettingsAsync();
            aiProviderSettings = await UserPreferenceService.GetAIProviderSettingsAsync();
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Failed to load settings: {ex.Message}", Severity.Error);
        }
        finally
        {
            isLoading = false;
            StateHasChanged();
        }
    }

    private async Task ReloadSettings()
    {
        await LoadSettings();
        tempOpenAIKey = string.Empty;
        tempGeminiKey = string.Empty;
        Snackbar.Add("Settings reloaded", Severity.Info);
    }

    private async Task SaveAllSettings()
    {
        try
        {
            isSaving = true;
            StateHasChanged();

            await UserPreferenceService.SetUserSettingsAsync(userSettings);
            await UserPreferenceService.SetAIProviderSettingsAsync(aiProviderSettings);

            Snackbar.Add("Settings saved successfully", Severity.Success);
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Failed to save settings: {ex.Message}", Severity.Error);
        }
        finally
        {
            isSaving = false;
            StateHasChanged();
        }
    }

    private async Task ValidateAndSaveApiKey(string provider, string apiKey)
    {
        var logger = LoggerFactory.CreateLogger<Settings>();

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            logger.LogWarning("API key validation failed for {Provider}: Empty or whitespace key", provider);
            Snackbar.Add("Please enter an API key", Severity.Warning);
            return;
        }

        // Log key format for debugging (safe logging - only first 4 and last 4 characters)
        var safeKeyDisplay = apiKey.Length > 8
            ? $"{apiKey[..4]}...{apiKey[^4..]}"
            : "****";
        logger.LogInformation("Starting API key validation for {Provider} (key format: {SafeKey})", provider, safeKeyDisplay);

        try
        {
            isValidatingKey = true;
            currentValidatingProvider = provider;
            StateHasChanged();

            logger.LogInformation("Calling UserPreferenceService.ValidateApiKeyAsync for {Provider}", provider);
            var isValid = await UserPreferenceService.ValidateApiKeyAsync(provider, apiKey);
            logger.LogInformation("API key validation result for {Provider}: {IsValid}", provider, isValid);

            if (isValid)
            {
                logger.LogInformation("Updating AI provider settings for {Provider}", provider);

                // Update the appropriate API key
                if (provider == "OpenAI")
                {
                    aiProviderSettings.OpenAIApiKey = apiKey;
                    aiProviderSettings.OpenAIEnabled = true;
                    tempOpenAIKey = string.Empty;
                    logger.LogInformation("Updated OpenAI settings: Enabled={Enabled}", aiProviderSettings.OpenAIEnabled);
                }
                else if (provider == "Gemini")
                {
                    aiProviderSettings.GeminiApiKey = apiKey;
                    aiProviderSettings.GeminiEnabled = true;
                    tempGeminiKey = string.Empty;
                    logger.LogInformation("Updated Gemini settings: Enabled={Enabled}", aiProviderSettings.GeminiEnabled);
                }

                logger.LogInformation("Saving AI provider settings to database for {Provider}", provider);
                await UserPreferenceService.SetAIProviderSettingsAsync(aiProviderSettings);
                logger.LogInformation("Successfully saved {Provider} API key and settings", provider);

                Snackbar.Add($"{provider} API key validated and saved successfully", Severity.Success);
            }
            else
            {
                logger.LogWarning("API key validation failed for {Provider}: Invalid key", provider);
                Snackbar.Add($"Invalid {provider} API key. Please check and try again.", Severity.Error);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Exception during API key validation and save for {Provider}", provider);
            Snackbar.Add($"Failed to validate {provider} API key: {ex.Message}", Severity.Error);
        }
        finally
        {
            logger.LogInformation("Completed API key validation process for {Provider}", provider);
            isValidatingKey = false;
            currentValidatingProvider = string.Empty;
            StateHasChanged();
        }
    }

    private async Task RemoveApiKey(string provider)
    {
        try
        {
            if (provider == "OpenAI")
            {
                aiProviderSettings.OpenAIApiKey = string.Empty;
                aiProviderSettings.OpenAIEnabled = false;
            }
            else if (provider == "Gemini")
            {
                aiProviderSettings.GeminiApiKey = string.Empty;
                aiProviderSettings.GeminiEnabled = false;
            }

            await UserPreferenceService.SetAIProviderSettingsAsync(aiProviderSettings);
            Snackbar.Add($"{provider} API key removed", Severity.Info);
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Failed to remove {provider} API key: {ex.Message}", Severity.Error);
        }
    }

    private async Task ExportSettings()
    {
        try
        {
            var allPreferences = await UserPreferenceService.GetAllPreferencesAsync();

            // Remove sensitive data from export
            var exportData = allPreferences.Where(kvp =>
                !kvp.Key.Contains("ApiKey") &&
                !kvp.Key.Contains("Password") &&
                !kvp.Key.Contains("Secret"))
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

            var json = JsonSerializer.Serialize(exportData, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            var bytes = System.Text.Encoding.UTF8.GetBytes(json);
            var fileName = $"settings_export_{DateTime.Now:yyyyMMdd_HHmmss}.json";

            await JSRuntime.InvokeVoidAsync("downloadFile", fileName, Convert.ToBase64String(bytes));
            Snackbar.Add("Settings exported successfully", Severity.Success);
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Failed to export settings: {ex.Message}", Severity.Error);
        }
    }

    private async Task ImportSettings(InputFileChangeEventArgs e)
    {
        try
        {
            var file = e.File;
            if (file == null || !file.Name.EndsWith(".json"))
            {
                Snackbar.Add("Please select a valid JSON file", Severity.Warning);
                return;
            }

            using var stream = file.OpenReadStream();
            using var reader = new StreamReader(stream);
            var content = await reader.ReadToEndAsync();

            var importedSettings = JsonSerializer.Deserialize<Dictionary<string, string>>(content);
            if (importedSettings == null)
            {
                Snackbar.Add("Invalid settings file format", Severity.Error);
                return;
            }

            // Apply imported settings (excluding sensitive data)
            foreach (var kvp in importedSettings)
            {
                if (!kvp.Key.Contains("ApiKey") && !kvp.Key.Contains("Password") && !kvp.Key.Contains("Secret"))
                {
                    await UserPreferenceService.SetPreferenceAsync(kvp.Key, kvp.Value);
                }
            }

            await LoadSettings();
            Snackbar.Add($"Settings imported successfully ({importedSettings.Count} preferences)", Severity.Success);
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Failed to import settings: {ex.Message}", Severity.Error);
        }
    }

    private async Task ResetToDefaults()
    {
        var confirm = await JSRuntime.InvokeAsync<bool>("confirm",
            "Are you sure you want to reset all settings to defaults? This action cannot be undone.");

        if (confirm)
        {
            try
            {
                await UserPreferenceService.ResetToDefaultsAsync();
                await LoadSettings();
                Snackbar.Add("Settings reset to defaults", Severity.Success);
            }
            catch (Exception ex)
            {
                Snackbar.Add($"Failed to reset settings: {ex.Message}", Severity.Error);
            }
        }
    }
}