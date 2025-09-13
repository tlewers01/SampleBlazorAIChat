using Microsoft.AspNetCore.Components.Forms;
using SampleBlazorAIChat.Models;
using SampleBlazorAIChat.Models.FileUpload;

namespace SampleBlazorAIChat.Services.FileProcessing;

public interface IFileStorageService
{
    Task<FileUploadResult> StoreFileAsync(IBrowserFile file, int conversationId);
    Task<FileUploadResult> StoreFileAsync(Stream fileStream, string fileName, string contentType, int conversationId);
    Task<bool> DeleteFileAsync(int fileId);
    Task<bool> DeleteFileAsync(string filePath);
    Task<ConversationFile?> GetFileAsync(int fileId);
    Task<List<ConversationFile>> GetFilesForConversationAsync(int conversationId);
    Task<Stream?> GetFileStreamAsync(int fileId);
    Task<Stream?> GetFileStreamAsync(string filePath);
    Task CleanupOldFilesAsync();
    string GenerateUniqueFileName(string originalFileName);
    string GetStorageDirectory();
}