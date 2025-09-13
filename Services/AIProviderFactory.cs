using SampleBlazorAIChat.Models.Configuration;
using SampleBlazorAIChat.Services.AI;
using SampleBlazorAIChat.Services.Interfaces;

namespace SampleBlazorAIChat.Services;

public class AIProviderFactory : IAIProviderFactory
{
    private readonly IServiceProvider _serviceProvider;
    private readonly Dictionary<string, Type> _providerTypes;

    public AIProviderFactory(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
        _providerTypes = new Dictionary<string, Type>
        {
            { AIProviders.OpenAI, typeof(OpenAIProviderService) },
            { AIProviders.Gemini, typeof(GeminiProviderService) }
        };
    }

    public IAIProviderService GetProvider(string providerName)
    {
        if (!_providerTypes.TryGetValue(providerName, out var providerType))
            throw new NotSupportedException($"Provider '{providerName}' is not supported");

        var service = _serviceProvider.GetService(providerType) as IAIProviderService;
        if (service == null)
            throw new InvalidOperationException($"Failed to resolve service for provider '{providerName}'");

        return service;
    }

    public List<string> GetAvailableProviders()
    {
        return _providerTypes.Keys.ToList();
    }

    public bool IsProviderSupported(string providerName)
    {
        return _providerTypes.ContainsKey(providerName);
    }
}