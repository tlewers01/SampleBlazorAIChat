using Microsoft.AspNetCore.Components.Forms;
using SampleBlazorAIChat.Models.FileUpload;

namespace SampleBlazorAIChat.Services.FileProcessing;

public interface IFileValidationService
{
    Task<FileValidationResult> ValidateFileAsync(IBrowserFile file);
    Task<FileValidationResult> ValidateFileAsync(Stream fileStream, string fileName, string contentType);
    bool IsFileTypeSupported(string extension);
    bool IsMimeTypeSupported(string mimeType);
    string SanitizeFileName(string fileName);
    Task<string?> DetectMimeTypeAsync(Stream fileStream);
}