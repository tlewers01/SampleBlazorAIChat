namespace SampleBlazorAIChat.Services.Interfaces;

public interface IAIProviderFactory
{
    IAIProviderService GetProvider(string providerName);
    List<string> GetAvailableProviders();
    bool IsProviderSupported(string providerName);
}