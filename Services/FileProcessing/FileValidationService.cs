using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Options;
using SampleBlazorAIChat.Models.FileUpload;
using SampleBlazorAIChat.Utilities;
using System.IO;
using System.Text.RegularExpressions;

namespace SampleBlazorAIChat.Services.FileProcessing;

public class FileValidationService : IFileValidationService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<FileValidationService> _logger;
    private readonly long _maxFileSize;
    private readonly List<string> _allowedExtensions;
    private readonly List<string> _allowedMimeTypes;

    public FileValidationService(IConfiguration configuration, ILogger<FileValidationService> logger)
    {
        _configuration = configuration;
        _logger = logger;

        _maxFileSize = _configuration.GetValue<long>("FileUpload:MaxFileSize", 10485760); // 10MB default
        _allowedExtensions = _configuration.GetSection("FileUpload:AllowedExtensions").Get<List<string>>() ?? new List<string>();
        _allowedMimeTypes = _configuration.GetSection("FileUpload:AllowedMimeTypes").Get<List<string>>() ?? new List<string>();
    }

    public async Task<FileValidationResult> ValidateFileAsync(IBrowserFile file)
    {
        var result = new FileValidationResult { IsValid = true };

        try
        {
            result.SanitizedFileName = SanitizeFileName(file.Name);

            if (file.Size > _maxFileSize)
            {
                result.IsValid = false;
                result.Errors.Add($"File size ({FormatFileSize(file.Size)}) exceeds maximum allowed size ({FormatFileSize(_maxFileSize)})");
            }

            if (file.Size == 0)
            {
                result.IsValid = false;
                result.Errors.Add("File is empty");
            }

            var extension = Path.GetExtension(file.Name).ToLowerInvariant();
            if (!IsFileTypeSupported(extension))
            {
                result.IsValid = false;
                result.Errors.Add($"File type '{extension}' is not supported. Allowed types: {string.Join(", ", _allowedExtensions)}");
            }

            using var stream = file.OpenReadStream(_maxFileSize);
            var detectedMimeType = await DetectMimeTypeAsync(stream);
            result.DetectedMimeType = detectedMimeType;

            if (!string.IsNullOrEmpty(detectedMimeType) && !IsMimeTypeSupported(detectedMimeType))
            {
                result.IsValid = false;
                result.Errors.Add($"MIME type '{detectedMimeType}' is not supported");
            }

            var expectedMimeType = FileExtensions.ExtensionToMimeType.GetValueOrDefault(extension);
            if (!string.IsNullOrEmpty(expectedMimeType) && !string.IsNullOrEmpty(detectedMimeType))
            {
                if (detectedMimeType != expectedMimeType && detectedMimeType != file.ContentType)
                {
                    _logger.LogWarning("MIME type mismatch for file {FileName}. Expected: {Expected}, Detected: {Detected}, Reported: {Reported}",
                        file.Name, expectedMimeType, detectedMimeType, file.ContentType);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating file {FileName}", file.Name);
            result.IsValid = false;
            result.Errors.Add("An error occurred while validating the file");
        }

        return result;
    }

    public async Task<FileValidationResult> ValidateFileAsync(Stream fileStream, string fileName, string contentType)
    {
        var result = new FileValidationResult { IsValid = true };

        try
        {
            result.SanitizedFileName = SanitizeFileName(fileName);

            if (fileStream.Length > _maxFileSize)
            {
                result.IsValid = false;
                result.Errors.Add($"File size ({FormatFileSize(fileStream.Length)}) exceeds maximum allowed size ({FormatFileSize(_maxFileSize)})");
            }

            if (fileStream.Length == 0)
            {
                result.IsValid = false;
                result.Errors.Add("File is empty");
            }

            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            if (!IsFileTypeSupported(extension))
            {
                result.IsValid = false;
                result.Errors.Add($"File type '{extension}' is not supported. Allowed types: {string.Join(", ", _allowedExtensions)}");
            }

            var detectedMimeType = await DetectMimeTypeAsync(fileStream);
            result.DetectedMimeType = detectedMimeType;

            if (!string.IsNullOrEmpty(detectedMimeType) && !IsMimeTypeSupported(detectedMimeType))
            {
                result.IsValid = false;
                result.Errors.Add($"MIME type '{detectedMimeType}' is not supported");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating file {FileName}", fileName);
            result.IsValid = false;
            result.Errors.Add("An error occurred while validating the file");
        }

        return result;
    }

    public bool IsFileTypeSupported(string extension)
    {
        return _allowedExtensions.Contains(extension.ToLowerInvariant());
    }

    public bool IsMimeTypeSupported(string mimeType)
    {
        return _allowedMimeTypes.Contains(mimeType);
    }

    public string SanitizeFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return "file";

        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = string.Join("_", fileName.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));

        sanitized = Regex.Replace(sanitized, @"[^\w\-_\.]", "_");
        sanitized = Regex.Replace(sanitized, @"_+", "_");
        sanitized = sanitized.Trim('_', '.');

        if (sanitized.Length > 200)
        {
            var extension = Path.GetExtension(sanitized);
            var nameWithoutExtension = Path.GetFileNameWithoutExtension(sanitized);
            sanitized = nameWithoutExtension.Substring(0, 200 - extension.Length) + extension;
        }

        return string.IsNullOrEmpty(sanitized) ? "file" : sanitized;
    }

    public async Task<string?> DetectMimeTypeAsync(Stream fileStream)
    {
        try
        {
            var originalPosition = fileStream.Position;
            fileStream.Position = 0;

            var buffer = new byte[256];
            var bytesRead = await fileStream.ReadAsync(buffer, 0, buffer.Length);
            fileStream.Position = originalPosition;

            if (bytesRead == 0)
                return null;

            if (bytesRead >= 4 && buffer[0] == 0x25 && buffer[1] == 0x50 && buffer[2] == 0x44 && buffer[3] == 0x46)
                return "application/pdf";

            if (bytesRead >= 4 && buffer[0] == 0x50 && buffer[1] == 0x4B && buffer[2] == 0x03 && buffer[3] == 0x04)
                return "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

            var text = System.Text.Encoding.UTF8.GetString(buffer, 0, bytesRead);
            if (IsLikelyTextContent(text))
            {
                if (text.Contains("# ") || text.Contains("## ") || text.Contains("```"))
                    return "text/markdown";
                return "text/plain";
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to detect MIME type from stream");
            return null;
        }
    }

    private static bool IsLikelyTextContent(string content)
    {
        if (string.IsNullOrEmpty(content))
            return false;

        var printableCount = content.Count(c => !char.IsControl(c) || char.IsWhiteSpace(c));
        var ratio = (double)printableCount / content.Length;

        return ratio > 0.85;
    }

    private static string FormatFileSize(long bytes)
    {
        string[] suffixes = { "B", "KB", "MB", "GB" };
        int suffixIndex = 0;
        double size = bytes;

        while (size >= 1024 && suffixIndex < suffixes.Length - 1)
        {
            size /= 1024;
            suffixIndex++;
        }

        return $"{size:F1} {suffixes[suffixIndex]}";
    }
}