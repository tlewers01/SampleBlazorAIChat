using SampleBlazorAIChat.Models.FileUpload;

namespace SampleBlazorAIChat.Services.FileProcessing;

public interface ITextExtractionService
{
    Task<string> ExtractTextAsync(Stream fileStream, string fileName, string mimeType, FileProcessingOptions? options = null);
    Task<string> ExtractTextFromPdfAsync(Stream fileStream, FileProcessingOptions? options = null);
    Task<string> ExtractTextFromDocxAsync(Stream fileStream, FileProcessingOptions? options = null);
    Task<string> ExtractTextFromMarkdownAsync(Stream fileStream, FileProcessingOptions? options = null);
    Task<string> ExtractTextFromPlainTextAsync(Stream fileStream, FileProcessingOptions? options = null);
    int EstimateTokenCount(string text);
    bool CanExtractText(string mimeType);
}