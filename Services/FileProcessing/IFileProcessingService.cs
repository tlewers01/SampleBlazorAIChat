using Microsoft.AspNetCore.Components.Forms;
using SampleBlazorAIChat.Models;
using SampleBlazorAIChat.Models.FileUpload;

namespace SampleBlazorAIChat.Services.FileProcessing;

public interface IFileProcessingService
{
    Task<FileUploadResult> ProcessFileAsync(IBrowserFile file, int conversationId, FileProcessingOptions? options = null);
    Task<FileUploadResult> ProcessFileAsync(Stream fileStream, string fileName, string contentType, int conversationId, FileProcessingOptions? options = null);
    Task<List<ConversationFile>> GetFilesForConversationAsync(int conversationId);
    Task<ConversationFile?> GetFileAsync(int fileId);
    Task<bool> DeleteFileAsync(int fileId);
    Task<TokenUsageInfo> CalculateTokenUsageAsync(int conversationId, string? additionalText = null);
    Task<bool> CanAddFileToConversationAsync(int conversationId, long fileSize);
    Task<Stream?> GetFileStreamAsync(int fileId);
    Task CleanupOldFilesAsync();
    Task<FileValidationResult> ValidateFileAsync(IBrowserFile file);
    Task<string?> ExtractTextFromFileAsync(int fileId, FileProcessingOptions? options = null);
}