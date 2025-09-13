namespace SampleBlazorAIChat.Services.Interfaces;

public interface IConfigurationService
{
    Task<string?> GetValueAsync(string key);
    Task SetValueAsync(string key, string value, bool encrypt = false);
    Task<string?> GetEncryptedValueAsync(string key);
    Task SetEncryptedValueAsync(string key, string value);
    Task<T?> GetValueAsync<T>(string key);
    Task SetValueAsync<T>(string key, T value);
}