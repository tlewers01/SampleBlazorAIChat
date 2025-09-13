using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using SampleBlazorAIChat.Data;
using SampleBlazorAIChat.Models;
using SampleBlazorAIChat.Services.Interfaces;

namespace SampleBlazorAIChat.Services;

public class ConfigurationService : IConfigurationService
{
    private readonly ApplicationDbContext _context;
    private readonly IDataProtector _protector;
    private readonly ILogger<ConfigurationService> _logger;

    public ConfigurationService(
        ApplicationDbContext context,
        IDataProtectionProvider dataProtectionProvider,
        ILogger<ConfigurationService> logger)
    {
        _context = context;
        _protector = dataProtectionProvider.CreateProtector("ConfigurationService");
        _logger = logger;
    }

    public async Task<string?> GetValueAsync(string key)
    {
        try
        {
            var config = await _context.Configurations
                .FirstOrDefaultAsync(c => c.Key == key);

            if (config == null)
                return null;

            return config.IsEncrypted
                ? _protector.Unprotect(config.Value)
                : config.Value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving configuration value for key: {Key}", key);
            throw;
        }
    }

    public async Task SetValueAsync(string key, string value, bool encrypt = false)
    {
        try
        {
            var config = await _context.Configurations
                .FirstOrDefaultAsync(c => c.Key == key);

            var encryptedValue = encrypt ? _protector.Protect(value) : value;

            if (config == null)
            {
                config = new AppConfiguration
                {
                    Key = key,
                    Value = encryptedValue,
                    IsEncrypted = encrypt,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                _context.Configurations.Add(config);
            }
            else
            {
                config.Value = encryptedValue;
                config.IsEncrypted = encrypt;
                config.UpdatedAt = DateTime.UtcNow;
                _context.Configurations.Update(config);
            }

            await _context.SaveChangesAsync();
            _logger.LogInformation("Configuration saved for key: {Key}", key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving configuration value for key: {Key}", key);
            throw;
        }
    }

    public async Task<string?> GetEncryptedValueAsync(string key)
    {
        return await GetValueAsync(key);
    }

    public async Task SetEncryptedValueAsync(string key, string value)
    {
        await SetValueAsync(key, value, encrypt: true);
    }

    public async Task<T?> GetValueAsync<T>(string key)
    {
        var value = await GetValueAsync(key);
        if (value == null)
            return default(T);

        if (typeof(T) == typeof(string))
            return (T)(object)value;

        try
        {
            return JsonSerializer.Deserialize<T>(value);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Error deserializing configuration value for key: {Key}", key);
            return default(T);
        }
    }

    public async Task SetValueAsync<T>(string key, T value)
    {
        string jsonValue;

        if (value is string stringValue)
            jsonValue = stringValue;
        else
            jsonValue = JsonSerializer.Serialize(value);

        await SetValueAsync(key, jsonValue);
    }
}