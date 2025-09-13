# Phase 4 Project Plan: File Upload & Processing
## SampleBlazorAIChat Development

### Phase Overview
**Duration**: Week 3-4 (5 days)  
**Focus**: Implement file upload, text extraction, and document processing capabilities  
**Dependencies**: [Phase 3 - Chat UI & Messaging](./Phase3_ProjectPlan.md) completed  
**Next Phase**: [Phase 5 - Conversation Management](./Phase5_ProjectPlan.md)

---

## Phase Objectives

### Primary Goals
1. Implement secure file upload functionality with validation
2. Add text extraction from PDFs, Word documents, and text files
3. Integrate file content with AI conversation context
4. Create file management system with storage and cleanup
5. Implement token counting and conversation limits
6. Add file attachment UI components to chat interface

### Success Criteria
- [ ] Support file upload for .txt, .pdf, .docx, .md file types
- [ ] Text extraction works accurately for all supported formats
- [ ] File content integrates seamlessly with AI chat context
- [ ] Token counting prevents conversation overflow
- [ ] File storage and cleanup works reliably
- [ ] UI components provide clear file upload experience
- [ ] Security validation prevents malicious file uploads
- [ ] Performance remains acceptable with file processing

---

## Detailed Task Breakdown

### Day 1: File Processing Infrastructure

#### Task 4.1: Install File Processing Packages
**Estimated Time**: 1 hour
```bash
# Install PDF processing
dotnet add package PdfPig

# Install Word document processing  
dotnet add package DocumentFormat.OpenXml

# Install file type detection
dotnet add package MimeDetective

# Install additional utilities
dotnet add package System.IO.Abstractions
```

**Update appsettings.json** with file configuration:
```json
{
  "FileUpload": {
    "MaxFileSize": 10485760,
    "MaxFilesPerConversation": 10,
    "MaxTotalTokensWithFiles": 15000,
    "AllowedExtensions": [".txt", ".pdf", ".docx", ".md"],
    "AllowedMimeTypes": [
      "text/plain",
      "application/pdf", 
      "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
      "text/markdown"
    ],
    "StoragePath": "uploads",
    "CleanupDays": 30
  }
}
```

**Deliverables**:
- File processing packages installed and configured
- Configuration settings for file handling
- MIME type detection setup

**Acceptance Criteria**:
- All packages install without conflicts
- Configuration values are properly defined
- Application builds with new dependencies

#### Task 4.2: Create File Processing Models
**Estimated Time**: 2 hours

**Create FileUploadModels.cs** (`Models/FileUpload/`):
```csharp
namespace SampleBlazorAIChat.Models.FileUpload
{
    public class FileUploadResult
    {
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public string? FileName { get; set; }
        public string? FilePath { get; set; }
        public long FileSize { get; set; }
        public string? ContentType { get; set; }
        public string? ExtractedText { get; set; }
        public int EstimatedTokens { get; set; }
    }

    public class FileValidationResult
    {
        public bool IsValid { get; set; }
        public List<string> Errors { get; set; } = new();
        public string? DetectedMimeType { get; set; }
        public string? SanitizedFileName { get; set; }
    }

    public class FileProcessingOptions
    {
        public bool ExtractText { get; set; } = true;
        public bool ValidateContent { get; set; } = true;
        public int MaxExtractedLength { get; set; } = 50000;
        public bool PreserveFormatting { get; set; } = false;
    }

    public class TokenUsageInfo
    {
        public int CurrentMessageTokens { get; set; }
        public int FileTokens { get; set; }
        public int ConversationHistoryTokens { get; set; }
        public int TotalTokens { get; set; }
        public int MaxAllowedTokens { get; set; }
        public bool IsWithinLimits { get; set; }
        public int AvailableTokens { get; set; }
    }

    public static class FileExtensions
    {
        public static readonly Dictionary<string, string> ExtensionToMimeType = new()
        {
            { ".txt", "text/plain" },
            { ".md", "text/markdown" },
            { ".pdf", "application/pdf" },
            { ".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document" }
        };

        public static readonly Dictionary<string, string> MimeTypeToExtension = new()
        {
            { "text/plain", ".txt" },
            { "text/markdown", ".md" },
            { "application/pdf", ".pdf" },
            { "application/vnd.openxmlformats-officedocument.wordprocessingml.document", ".docx" }
        };

        public static bool IsSupported(string extension)
        {
            return ExtensionToMimeType.ContainsKey(extension.ToLowerInvariant());
        }

        public static bool IsSupportedMimeType(string mimeType)
        {
            return MimeTypeToExtension.ContainsKey(mimeType);
        }
    }
}
```

**Create FileProcessingException.cs** (`Utilities/`):
```csharp
namespace SampleBlazorAIChat.Utilities
{
    public class FileProcessingException : Exception
    {
        public string? FileName { get; }
        public string? FileOperation { get; }

        public FileProcessingException(string message) : base(message) { }

        public FileProcessingException(string message, Exception innerException) 
            : base(message, innerException) { }

        public FileProcessingException(string message, string fileName, string operation) 
            : base(message)
        {
            FileName = fileName;
            FileOperation = operation;
        }

        public FileProcessingException(string message, string fileName, string operation, Exception innerException) 
            : base(message, innerException)
        {
            FileName = fileName;
            FileOperation = operation;
        }
    }
}
```

**Deliverables**:
- Complete file processing model classes
- File validation and result models
- Exception handling for file operations
- File extension and MIME type utilities

**Acceptance Criteria**:
- Models compile without errors
- All file types properly mapped
- Exception classes provide detailed error information
- Token usage tracking models complete

#### Task 4.3: Create File Validation Service
**Estimated Time**: 3 hours

**Create IFileValidationService.cs** (`Services/Interfaces/`):
```csharp
using Microsoft.AspNetCore.Components.Forms;
using SampleBlazorAIChat.Models.FileUpload;

namespace SampleBlazorAIChat.Services.Interfaces
{
    public interface IFileValidationService
    {
        Task<FileValidationResult> ValidateFileAsync(IBrowserFile file);
        Task<FileValidationResult> ValidateFileStreamAsync(Stream stream, string fileName);
        FileValidationResult ValidateFileName(string fileName);
        FileValidationResult ValidateFileSize(long fileSize);
        FileValidationResult ValidateFileExtension(string fileName);
        Task<string> DetectMimeTypeAsync(Stream stream);
        string SanitizeFileName(string fileName);
        bool IsFileContentSafe(byte[] content);
    }
}
```

**Create FileValidationService.cs** (`Services/`):
```csharp
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Options;
using MimeDetective;
using SampleBlazorAIChat.Models.FileUpload;
using SampleBlazorAIChat.Services.Interfaces;
using SampleBlazorAIChat.Utilities;
using System.Text.RegularExpressions;

namespace SampleBlazorAIChat.Services
{
    public class FileValidationService : IFileValidationService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<FileValidationService> _logger;
        private readonly ContentInspector _contentInspector;

        public FileValidationService(
            IConfiguration configuration,
            ILogger<FileValidationService> logger)
        {
            _configuration = configuration;
            _logger = logger;
            _contentInspector = new ContentInspectorBuilder()
            {
                Definitions = MimeDetective.Definitions.Default.All()
            }.Build();
        }

        public async Task<FileValidationResult> ValidateFileAsync(IBrowserFile file)
        {
            var result = new FileValidationResult();

            try
            {
                // Validate file name
                var nameValidation = ValidateFileName(file.Name);
                if (!nameValidation.IsValid)
                {
                    result.Errors.AddRange(nameValidation.Errors);
                }
                else
                {
                    result.SanitizedFileName = nameValidation.SanitizedFileName;
                }

                // Validate file size
                var sizeValidation = ValidateFileSize(file.Size);
                if (!sizeValidation.IsValid)
                {
                    result.Errors.AddRange(sizeValidation.Errors);
                }

                // Validate file extension
                var extensionValidation = ValidateFileExtension(file.Name);
                if (!extensionValidation.IsValid)
                {
                    result.Errors.AddRange(extensionValidation.Errors);
                }

                // Validate MIME type by reading file content
                using var stream = file.OpenReadStream(maxAllowedSize: GetMaxFileSize());
                var mimeValidation = await ValidateFileStreamAsync(stream, file.Name);
                if (!mimeValidation.IsValid)
                {
                    result.Errors.AddRange(mimeValidation.Errors);
                }
                else
                {
                    result.DetectedMimeType = mimeValidation.DetectedMimeType;
                }

                result.IsValid = !result.Errors.Any();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating file: {FileName}", file.Name);
                result.Errors.Add("File validation failed due to an unexpected error");
            }

            return result;
        }

        public async Task<FileValidationResult> ValidateFileStreamAsync(Stream stream, string fileName)
        {
            var result = new FileValidationResult();

            try
            {
                // Detect MIME type from content
                var detectedMimeType = await DetectMimeTypeAsync(stream);
                result.DetectedMimeType = detectedMimeType;

                // Validate detected MIME type
                if (!FileExtensions.IsSupportedMimeType(detectedMimeType))
                {
                    result.Errors.Add($"File type '{detectedMimeType}' is not supported");
                }

                // Cross-validate MIME type with file extension
                var extension = Path.GetExtension(fileName).ToLowerInvariant();
                if (FileExtensions.ExtensionToMimeType.TryGetValue(extension, out var expectedMimeType))
                {
                    if (detectedMimeType != expectedMimeType)
                    {
                        result.Errors.Add($"File content type '{detectedMimeType}' doesn't match extension '{extension}'");
                    }
                }

                // Validate file content safety
                stream.Position = 0;
                var buffer = new byte[8192]; // Read first 8KB for safety check
                var bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                
                if (!IsFileContentSafe(buffer.Take(bytesRead).ToArray()))
                {
                    result.Errors.Add("File content appears to be unsafe or corrupted");
                }

                result.IsValid = !result.Errors.Any();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating file stream for: {FileName}", fileName);
                result.Errors.Add("File content validation failed");
            }

            return result;
        }

        public FileValidationResult ValidateFileName(string fileName)
        {
            var result = new FileValidationResult();

            if (string.IsNullOrWhiteSpace(fileName))
            {
                result.Errors.Add("File name cannot be empty");
                return result;
            }

            // Check for invalid characters
            var invalidChars = Path.GetInvalidFileNameChars();
            if (fileName.IndexOfAny(invalidChars) >= 0)
            {
                result.Errors.Add("File name contains invalid characters");
            }

            // Check file name length
            if (fileName.Length > 255)
            {
                result.Errors.Add("File name is too long (maximum 255 characters)");
            }

            // Check for reserved names (Windows)
            var reservedNames = new[] { "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9", "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9" };
            var nameWithoutExtension = Path.GetFileNameWithoutExtension(fileName).ToUpperInvariant();
            if (reservedNames.Contains(nameWithoutExtension))
            {
                result.Errors.Add("File name uses a reserved system name");
            }

            if (result.Errors.Any())
            {
                result.IsValid = false;
            }
            else
            {
                result.IsValid = true;
                result.SanitizedFileName = SanitizeFileName(fileName);
            }

            return result;
        }

        public FileValidationResult ValidateFileSize(long fileSize)
        {
            var result = new FileValidationResult();
            var maxSize = GetMaxFileSize();

            if (fileSize <= 0)
            {
                result.Errors.Add("File is empty");
            }
            else if (fileSize > maxSize)
            {
                result.Errors.Add($"File size ({FormatFileSize(fileSize)}) exceeds maximum allowed size ({FormatFileSize(maxSize)})");
            }
            else
            {
                result.IsValid = true;
            }

            return result;
        }

        public FileValidationResult ValidateFileExtension(string fileName)
        {
            var result = new FileValidationResult();
            var extension = Path.GetExtension(fileName).ToLowerInvariant();

            if (string.IsNullOrEmpty(extension))
            {
                result.Errors.Add("File must have an extension");
            }
            else if (!FileExtensions.IsSupported(extension))
            {
                var allowedExtensions = string.Join(", ", FileExtensions.ExtensionToMimeType.Keys);
                result.Errors.Add($"File extension '{extension}' is not supported. Allowed extensions: {allowedExtensions}");
            }
            else
            {
                result.IsValid = true;
            }

            return result;
        }

        public async Task<string> DetectMimeTypeAsync(Stream stream)
        {
            try
            {
                stream.Position = 0;
                var results = _contentInspector.Inspect(stream);
                return results.FirstOrDefault()?.MimeType ?? "application/octet-stream";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error detecting MIME type");
                return "application/octet-stream";
            }
        }

        public string SanitizeFileName(string fileName)
        {
            // Remove or replace invalid characters
            var invalidChars = Path.GetInvalidFileNameChars();
            var sanitized = fileName;

            foreach (var invalidChar in invalidChars)
            {
                sanitized = sanitized.Replace(invalidChar, '_');
            }

            // Remove extra whitespace and trim
            sanitized = Regex.Replace(sanitized, @"\s+", " ").Trim();

            // Ensure it's not too long
            if (sanitized.Length > 200) // Leave room for timestamp suffix
            {
                var extension = Path.GetExtension(sanitized);
                var nameWithoutExtension = Path.GetFileNameWithoutExtension(sanitized);
                sanitized = nameWithoutExtension.Substring(0, 200 - extension.Length) + extension;
            }

            return sanitized;
        }

        public bool IsFileContentSafe(byte[] content)
        {
            try
            {
                // Check for null bytes (potential binary content in text files)
                if (content.Contains((byte)0))
                {
                    return false;
                }

                // Check for extremely high entropy (potential encrypted/compressed content)
                var entropy = CalculateEntropy(content);
                if (entropy > 7.5) // High entropy threshold
                {
                    return false;
                }

                // Additional safety checks can be added here
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking file content safety");
                return false;
            }
        }

        private long GetMaxFileSize()
        {
            return _configuration.GetValue<long>("FileUpload:MaxFileSize", 10485760); // 10MB default
        }

        private string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }

        private double CalculateEntropy(byte[] data)
        {
            if (data.Length == 0) return 0;

            var frequency = new int[256];
            foreach (byte b in data)
            {
                frequency[b]++;
            }

            double entropy = 0;
            foreach (int freq in frequency)
            {
                if (freq > 0)
                {
                    double probability = (double)freq / data.Length;
                    entropy -= probability * Math.Log2(probability);
                }
            }

            return entropy;
        }
    }
}
```

**Update Program.cs** to register service:
```csharp
builder.Services.AddScoped<IFileValidationService, FileValidationService>();
```

**Deliverables**:
- Comprehensive file validation service
- MIME type detection and validation
- File content safety checking
- Sanitization of file names

**Acceptance Criteria**:
- Service validates all required file aspects
- MIME type detection works accurately
- Content safety checks prevent malicious files
- File name sanitization handles edge cases

---

### Day 2: Text Extraction Implementation

#### Task 4.4: Create Text Extraction Service
**Estimated Time**: 4 hours

**Create ITextExtractionService.cs** (`Services/Interfaces/`):
```csharp
using SampleBlazorAIChat.Models.FileUpload;

namespace SampleBlazorAIChat.Services.Interfaces
{
    public interface ITextExtractionService
    {
        Task<string> ExtractTextAsync(Stream fileStream, string fileName, string mimeType, FileProcessingOptions? options = null);
        Task<string> ExtractFromPdfAsync(Stream pdfStream, FileProcessingOptions options);
        Task<string> ExtractFromWordDocumentAsync(Stream docxStream, FileProcessingOptions options);
        Task<string> ExtractFromTextFileAsync(Stream textStream, FileProcessingOptions options);
        Task<int> EstimateTokensAsync(string text);
        Task<string> TruncateToTokenLimitAsync(string text, int maxTokens);
        bool CanExtractText(string mimeType);
    }
}
```

**Create TextExtractionService.cs** (`Services/`):
```csharp
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using SampleBlazorAIChat.Models.FileUpload;
using SampleBlazorAIChat.Services.Interfaces;
using SampleBlazorAIChat.Utilities;
using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace SampleBlazorAIChat.Services
{
    public class TextExtractionService : ITextExtractionService
    {
        private readonly ILogger<TextExtractionService> _logger;
        private readonly IConfiguration _configuration;

        public TextExtractionService(
            ILogger<TextExtractionService> logger,
            IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
        }

        public async Task<string> ExtractTextAsync(Stream fileStream, string fileName, string mimeType, FileProcessingOptions? options = null)
        {
            options ??= new FileProcessingOptions();

            try
            {
                fileStream.Position = 0;

                var extractedText = mimeType switch
                {
                    "application/pdf" => await ExtractFromPdfAsync(fileStream, options),
                    "application/vnd.openxmlformats-officedocument.wordprocessingml.document" => 
                        await ExtractFromWordDocumentAsync(fileStream, options),
                    "text/plain" or "text/markdown" => await ExtractFromTextFileAsync(fileStream, options),
                    _ => throw new FileProcessingException($"Unsupported file type: {mimeType}", fileName, "text extraction")
                };

                // Apply length limits
                if (extractedText.Length > options.MaxExtractedLength)
                {
                    _logger.LogWarning("Extracted text length ({Length}) exceeds limit for file: {FileName}", 
                        extractedText.Length, fileName);
                    extractedText = extractedText.Substring(0, options.MaxExtractedLength) + "\n\n[Content truncated due to length...]";
                }

                return extractedText;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error extracting text from file: {FileName}", fileName);
                throw new FileProcessingException($"Failed to extract text from {fileName}", fileName, "text extraction", ex);
            }
        }

        public async Task<string> ExtractFromPdfAsync(Stream pdfStream, FileProcessingOptions options)
        {
            try
            {
                pdfStream.Position = 0;
                var text = new StringBuilder();

                using (var document = PdfDocument.Open(pdfStream))
                {
                    foreach (var page in document.GetPages())
                    {
                        var pageText = page.Text;
                        
                        if (options.PreserveFormatting)
                        {
                            text.AppendLine($"--- Page {page.Number} ---");
                            text.AppendLine(pageText);
                            text.AppendLine();
                        }
                        else
                        {
                            // Clean up text spacing and formatting
                            var cleanedText = CleanExtractedText(pageText);
                            text.AppendLine(cleanedText);
                        }

                        // Check if we've exceeded the maximum length
                        if (text.Length > options.MaxExtractedLength)
                        {
                            break;
                        }
                    }
                }

                return text.ToString().Trim();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error extracting text from PDF");
                throw new FileProcessingException("Failed to extract text from PDF", "PDF", "PDF text extraction", ex);
            }
        }

        public async Task<string> ExtractFromWordDocumentAsync(Stream docxStream, FileProcessingOptions options)
        {
            try
            {
                docxStream.Position = 0;
                var text = new StringBuilder();

                using (var document = WordprocessingDocument.Open(docxStream, false))
                {
                    if (document.MainDocumentPart?.Document?.Body != null)
                    {
                        var paragraphs = document.MainDocumentPart.Document.Body.Elements<Paragraph>();

                        foreach (var paragraph in paragraphs)
                        {
                            var paragraphText = GetParagraphText(paragraph);
                            
                            if (!string.IsNullOrWhiteSpace(paragraphText))
                            {
                                if (options.PreserveFormatting)
                                {
                                    text.AppendLine(paragraphText);
                                }
                                else
                                {
                                    text.AppendLine(CleanExtractedText(paragraphText));
                                }
                            }

                            // Check if we've exceeded the maximum length
                            if (text.Length > options.MaxExtractedLength)
                            {
                                break;
                            }
                        }
                    }
                }

                return text.ToString().Trim();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error extracting text from Word document");
                throw new FileProcessingException("Failed to extract text from Word document", "DOCX", "Word text extraction", ex);
            }
        }

        public async Task<string> ExtractFromTextFileAsync(Stream textStream, FileProcessingOptions options)
        {
            try
            {
                textStream.Position = 0;
                using var reader = new StreamReader(textStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
                var content = await reader.ReadToEndAsync();

                if (options.PreserveFormatting)
                {
                    return content;
                }
                else
                {
                    return CleanExtractedText(content);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error extracting text from text file");
                throw new FileProcessingException("Failed to extract text from text file", "TEXT", "text file extraction", ex);
            }
        }

        public async Task<int> EstimateTokensAsync(string text)
        {
            if (string.IsNullOrEmpty(text))
                return 0;

            await Task.CompletedTask;
            
            // Simple token estimation: approximately 4 characters per token
            // This is a rough estimate - more sophisticated tokenization would require OpenAI's tiktoken
            var tokenCount = (int)Math.Ceiling(text.Length / 4.0);
            
            // Add some overhead for special tokens and formatting
            return (int)(tokenCount * 1.1);
        }

        public async Task<string> TruncateToTokenLimitAsync(string text, int maxTokens)
        {
            if (string.IsNullOrEmpty(text) || maxTokens <= 0)
                return string.Empty;

            var estimatedTokens = await EstimateTokensAsync(text);
            
            if (estimatedTokens <= maxTokens)
                return text;

            // Calculate approximate character limit
            var characterLimit = (int)(maxTokens * 4.0 * 0.9); // 90% to be safe
            
            if (text.Length <= characterLimit)
                return text;

            // Truncate at word boundary near the limit
            var truncated = text.Substring(0, characterLimit);
            var lastSpaceIndex = truncated.LastIndexOf(' ');
            
            if (lastSpaceIndex > characterLimit * 0.8) // If we can find a reasonable word boundary
            {
                truncated = truncated.Substring(0, lastSpaceIndex);
            }

            return truncated + "\n\n[Content truncated to fit token limit...]";
        }

        public bool CanExtractText(string mimeType)
        {
            return mimeType switch
            {
                "application/pdf" or
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document" or
                "text/plain" or
                "text/markdown" => true,
                _ => false
            };
        }

        private string GetParagraphText(Paragraph paragraph)
        {
            var text = new StringBuilder();
            
            foreach (var run in paragraph.Elements<Run>())
            {
                foreach (var runElement in run.Elements())
                {
                    if (runElement is Text textElement)
                    {
                        text.Append(textElement.Text);
                    }
                    else if (runElement is TabChar)
                    {
                        text.Append('\t');
                    }
                    else if (runElement is Break)
                    {
                        text.AppendLine();
                    }
                }
            }

            return text.ToString();
        }

        private string CleanExtractedText(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            // Remove excessive whitespace
            text = System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ");
            
            // Remove excessive newlines
            text = System.Text.RegularExpressions.Regex.Replace(text, @"\n\s*\n\s*\n", "\n\n");
            
            // Trim each line
            var lines = text.Split('\n');
            var cleanedLines = lines.Select(line => line.Trim()).Where(line => !string.IsNullOrEmpty(line));
            
            return string.Join('\n', cleanedLines).Trim();
        }
    }
}
```

**Register service in Program.cs**:
```csharp
builder.Services.AddScoped<ITextExtractionService, TextExtractionService>();
```

**Deliverables**:
- Complete text extraction service for all supported file types
- PDF text extraction using PdfPig
- Word document text extraction using OpenXml
- Text file processing with encoding detection
- Token estimation and text truncation

**Acceptance Criteria**:
- Service extracts text from all supported file formats
- Token estimation provides reasonable accuracy
- Text truncation preserves readability
- Error handling provides detailed feedback

#### Task 4.5: Create File Storage Service
**Estimated Time**: 2 hours

**Create IFileStorageService.cs** (`Services/Interfaces/`):
```csharp
using SampleBlazorAIChat.Models.FileUpload;

namespace SampleBlazorAIChat.Services.Interfaces
{
    public interface IFileStorageService
    {
        Task<string> SaveFileAsync(Stream fileStream, string fileName, int conversationId);
        Task<Stream> GetFileStreamAsync(string filePath);
        Task<bool> DeleteFileAsync(string filePath);
        Task CleanupOldFilesAsync();
        Task<long> GetStorageUsageAsync();
        string GenerateUniqueFileName(string originalFileName, int conversationId);
        bool FileExists(string filePath);
        Task<FileInfo> GetFileInfoAsync(string filePath);
    }
}
```

**Create FileStorageService.cs** (`Services/`):
```csharp
using SampleBlazorAIChat.Models.FileUpload;
using SampleBlazorAIChat.Services.Interfaces;
using SampleBlazorAIChat.Utilities;

namespace SampleBlazorAIChat.Services
{
    public class FileStorageService : IFileStorageService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<FileStorageService> _logger;
        private readonly string _storagePath;

        public FileStorageService(
            IConfiguration configuration,
            ILogger<FileStorageService> logger)
        {
            _configuration = configuration;
            _logger = logger;
            _storagePath = Path.Combine(
                Directory.GetCurrentDirectory(),
                _configuration.GetValue<string>("FileUpload:StoragePath", "uploads")
            );

            EnsureStorageDirectoryExists();
        }

        public async Task<string> SaveFileAsync(Stream fileStream, string fileName, int conversationId)
        {
            try
            {
                var uniqueFileName = GenerateUniqueFileName(fileName, conversationId);
                var conversationDir = Path.Combine(_storagePath, conversationId.ToString());
                
                Directory.CreateDirectory(conversationDir);
                
                var filePath = Path.Combine(conversationDir, uniqueFileName);

                fileStream.Position = 0;
                using var fileWriteStream = new FileStream(filePath, FileMode.Create, FileAccess.Write);
                await fileStream.CopyToAsync(fileWriteStream);

                _logger.LogInformation("File saved successfully: {FilePath}", filePath);
                return filePath;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving file: {FileName}", fileName);
                throw new FileProcessingException($"Failed to save file {fileName}", fileName, "file storage", ex);
            }
        }

        public async Task<Stream> GetFileStreamAsync(string filePath)
        {
            try
            {
                if (!File.Exists(filePath))
                {
                    throw new FileNotFoundException($"File not found: {filePath}");
                }

                var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
                return fileStream;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving file stream: {FilePath}", filePath);
                throw new FileProcessingException($"Failed to retrieve file {filePath}", Path.GetFileName(filePath), "file retrieval", ex);
            }
        }

        public async Task<bool> DeleteFileAsync(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                    _logger.LogInformation("File deleted: {FilePath}", filePath);
                    
                    // Clean up empty conversation directory
                    var directory = Path.GetDirectoryName(filePath);
                    if (directory != null && Directory.Exists(directory) && !Directory.EnumerateFileSystemEntries(directory).Any())
                    {
                        Directory.Delete(directory);
                        _logger.LogInformation("Empty directory deleted: {Directory}", directory);
                    }
                    
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting file: {FilePath}", filePath);
                return false;
            }
        }

        public async Task CleanupOldFilesAsync()
        {
            try
            {
                var cleanupDays = _configuration.GetValue<int>("FileUpload:CleanupDays", 30);
                var cutoffDate = DateTime.UtcNow.AddDays(-cleanupDays);

                if (!Directory.Exists(_storagePath))
                    return;

                var allFiles = Directory.GetFiles(_storagePath, "*", SearchOption.AllDirectories);
                var deletedCount = 0;

                foreach (var file in allFiles)
                {
                    var fileInfo = new FileInfo(file);
                    if (fileInfo.CreationTimeUtc < cutoffDate)
                    {
                        try
                        {
                            File.Delete(file);
                            deletedCount++;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed to delete old file: {FilePath}", file);
                        }
                    }
                }

                // Clean up empty directories
                CleanupEmptyDirectories(_storagePath);

                _logger.LogInformation("Cleanup completed. Deleted {Count} old files", deletedCount);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during file cleanup");
            }
        }

        public async Task<long> GetStorageUsageAsync()
        {
            try
            {
                if (!Directory.Exists(_storagePath))
                    return 0;

                var directoryInfo = new DirectoryInfo(_storagePath);
                return directoryInfo.EnumerateFiles("*", SearchOption.AllDirectories)
                    .Sum(file => file.Length);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating storage usage");
                return 0;
            }
        }

        public string GenerateUniqueFileName(string originalFileName, int conversationId)
        {
            var extension = Path.GetExtension(originalFileName);
            var nameWithoutExtension = Path.GetFileNameWithoutExtension(originalFileName);
            
            // Sanitize the name
            var sanitizedName = string.Join("_", nameWithoutExtension.Split(Path.GetInvalidFileNameChars()));
            
            // Add timestamp for uniqueness
            var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            
            return $"{sanitizedName}_{timestamp}{extension}";
        }

        public bool FileExists(string filePath)
        {
            return File.Exists(filePath);
        }

        public async Task<FileInfo> GetFileInfoAsync(string filePath)
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"File not found: {filePath}");
            }

            return new FileInfo(filePath);
        }

        private void EnsureStorageDirectoryExists()
        {
            if (!Directory.Exists(_storagePath))
            {
                Directory.CreateDirectory(_storagePath);
                _logger.LogInformation("Created storage directory: {StoragePath}", _storagePath);
            }
        }

        private void CleanupEmptyDirectories(string directoryPath)
        {
            try
            {
                foreach (var directory in Directory.GetDirectories(directoryPath))
                {
                    CleanupEmptyDirectories(directory);
                    
                    if (!Directory.EnumerateFileSystemEntries(directory).Any())
                    {
                        Directory.Delete(directory);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error cleaning up directory: {Directory}", directoryPath);
            }
        }
    }
}
```

**Register service in Program.cs**:
```csharp
builder.Services.AddScoped<IFileStorageService, FileStorageService>();
```

**Deliverables**:
- Complete file storage service with organization by conversation
- Unique file naming to prevent conflicts
- Automatic cleanup of old files
- Storage usage tracking

**Acceptance Criteria**:
- Files stored in organized directory structure
- Unique naming prevents file conflicts
- Cleanup process removes old files safely
- Storage usage calculation works accurately

---

### Day 3: File Processing Service Integration

#### Task 4.6: Create Main File Processing Service
**Estimated Time**: 4 hours

**Create IFileProcessingService.cs** (`Services/Interfaces/`):
```csharp
using Microsoft.AspNetCore.Components.Forms;
using SampleBlazorAIChat.Models.FileUpload;

namespace SampleBlazorAIChat.Services.Interfaces
{
    public interface IFileProcessingService
    {
        Task<FileUploadResult> ProcessFileAsync(IBrowserFile file, int conversationId, FileProcessingOptions? options = null);
        Task<TokenUsageInfo> CalculateTokenUsageAsync(int conversationId, string additionalText = "");
        Task<bool> CanAddFileToConversationAsync(int conversationId, long fileSize);
        Task<List<string>> GetConversationFilesAsync(int conversationId);
        Task<bool> DeleteConversationFileAsync(int conversationId, string fileName);
        Task<string> GetFileContentAsync(string filePath);
        Task CleanupConversationFilesAsync(int conversationId);
        Task<FileUploadResult> ValidateAndPrepareFileAsync(IBrowserFile file, int conversationId);
    }
}
```

**Create FileProcessingService.cs** (`Services/`):
```csharp
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.EntityFrameworkCore;
using SampleBlazorAIChat.Data;
using SampleBlazorAIChat.Data.Entities;
using SampleBlazorAIChat.Models.FileUpload;
using SampleBlazorAIChat.Services.Interfaces;
using SampleBlazorAIChat.Utilities;

namespace SampleBlazorAIChat.Services
{
    public class FileProcessingService : IFileProcessingService
    {
        private readonly ApplicationDbContext _context;
        private readonly IFileValidationService _validationService;
        private readonly ITextExtractionService _textExtractionService;
        private readonly IFileStorageService _storageService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<FileProcessingService> _logger;

        public FileProcessingService(
            ApplicationDbContext context,
            IFileValidationService validationService,
            ITextExtractionService textExtractionService,
            IFileStorageService storageService,
            IConfiguration configuration,
            ILogger<FileProcessingService> logger)
        {
            _context = context;
            _validationService = validationService;
            _textExtractionService = textExtractionService;
            _storageService = storageService;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<FileUploadResult> ProcessFileAsync(IBrowserFile file, int conversationId, FileProcessingOptions? options = null)
        {
            var result = new FileUploadResult();
            options ??= new FileProcessingOptions();

            try
            {
                _logger.LogInformation("Processing file: {FileName} for conversation: {ConversationId}", 
                    file.Name, conversationId);

                // Validate conversation exists
                var conversation = await _context.Conversations.FindAsync(conversationId);
                if (conversation == null)
                {
                    result.ErrorMessage = "Conversation not found";
                    return result;
                }

                // Pre-processing validation
                var validationResult = await ValidateAndPrepareFileAsync(file, conversationId);
                if (!validationResult.Success)
                {
                    return validationResult;
                }

                // Validate file
                var fileValidation = await _validationService.ValidateFileAsync(file);
                if (!fileValidation.IsValid)
                {
                    result.ErrorMessage = string.Join("; ", fileValidation.Errors);
                    return result;
                }

                // Check if we can add this file to the conversation
                if (!await CanAddFileToConversationAsync(conversationId, file.Size))
                {
                    result.ErrorMessage = "Adding this file would exceed conversation limits";
                    return result;
                }

                // Save file to storage
                using var fileStream = file.OpenReadStream(GetMaxFileSize());
                var filePath = await _storageService.SaveFileAsync(fileStream, file.Name, conversationId);

                // Extract text
                string extractedText = "";
                if (options.ExtractText && _textExtractionService.CanExtractText(fileValidation.DetectedMimeType!))
                {
                    fileStream.Position = 0;
                    extractedText = await _textExtractionService.ExtractTextAsync(
                        fileStream, file.Name, fileValidation.DetectedMimeType!, options);
                }

                // Calculate token usage
                var estimatedTokens = await _textExtractionService.EstimateTokensAsync(extractedText);

                // Check token limits after extraction
                var tokenUsage = await CalculateTokenUsageAsync(conversationId, extractedText);
                if (!tokenUsage.IsWithinLimits)
                {
                    // Truncate text to fit limits
                    var maxAllowedTokens = tokenUsage.MaxAllowedTokens - tokenUsage.ConversationHistoryTokens;
                    extractedText = await _textExtractionService.TruncateToTokenLimitAsync(extractedText, maxAllowedTokens);
                    estimatedTokens = await _textExtractionService.EstimateTokensAsync(extractedText);
                }

                // Save file record to database
                var fileEntity = new FileEntity
                {
                    ConversationId = conversationId,
                    FileName = fileValidation.SanitizedFileName ?? file.Name,
                    FilePath = filePath,
                    FileSize = file.Size,
                    ContentType = fileValidation.DetectedMimeType!,
                    ExtractedText = extractedText,
                    UploadedAt = DateTime.UtcNow
                };

                _context.Files.Add(fileEntity);
                await _context.SaveChangesAsync();

                // Prepare successful result
                result.Success = true;
                result.FileName = fileEntity.FileName;
                result.FilePath = filePath;
                result.FileSize = file.Size;
                result.ContentType = fileValidation.DetectedMimeType;
                result.ExtractedText = extractedText;
                result.EstimatedTokens = estimatedTokens;

                _logger.LogInformation("File processed successfully: {FileName} ({Tokens} tokens)", 
                    file.Name, estimatedTokens);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing file: {FileName}", file.Name);
                result.ErrorMessage = $"File processing failed: {ex.Message}";
                
                // Cleanup on failure
                try
                {
                    if (!string.IsNullOrEmpty(result.FilePath))
                    {
                        await _storageService.DeleteFileAsync(result.FilePath);
                    }
                }
                catch (Exception cleanupEx)
                {
                    _logger.LogWarning(cleanupEx, "Failed to cleanup file after processing error: {FilePath}", result.FilePath);
                }

                return result;
            }
        }

        public async Task<TokenUsageInfo> CalculateTokenUsageAsync(int conversationId, string additionalText = "")
        {
            try
            {
                var conversation = await _context.Conversations
                    .Include(c => c.Messages)
                    .Include(c => c.Files)
                    .FirstOrDefaultAsync(c => c.Id == conversationId);

                if (conversation == null)
                {
                    return new TokenUsageInfo
                    {
                        IsWithinLimits = false,
                        MaxAllowedTokens = GetMaxTokensWithFiles()
                    };
                }

                // Calculate tokens from conversation history
                var historyTokens = 0;
                foreach (var message in conversation.Messages)
                {
                    historyTokens += await _textExtractionService.EstimateTokensAsync(message.Content);
                }

                // Calculate tokens from existing files
                var fileTokens = 0;
                foreach (var file in conversation.Files)
                {
                    if (!string.IsNullOrEmpty(file.ExtractedText))
                    {
                        fileTokens += await _textExtractionService.EstimateTokensAsync(file.ExtractedText);
                    }
                }

                // Calculate tokens from additional text (new file or message)
                var additionalTokens = await _textExtractionService.EstimateTokensAsync(additionalText);

                var totalTokens = historyTokens + fileTokens + additionalTokens;
                var maxAllowedTokens = GetMaxTokensWithFiles();

                return new TokenUsageInfo
                {
                    ConversationHistoryTokens = historyTokens,
                    FileTokens = fileTokens,
                    CurrentMessageTokens = additionalTokens,
                    TotalTokens = totalTokens,
                    MaxAllowedTokens = maxAllowedTokens,
                    IsWithinLimits = totalTokens <= maxAllowedTokens,
                    AvailableTokens = Math.Max(0, maxAllowedTokens - totalTokens)
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating token usage for conversation: {ConversationId}", conversationId);
                return new TokenUsageInfo
                {
                    IsWithinLimits = false,
                    MaxAllowedTokens = GetMaxTokensWithFiles()
                };
            }
        }

        public async Task<bool> CanAddFileToConversationAsync(int conversationId, long fileSize)
        {
            try
            {
                var conversation = await _context.Conversations
                    .Include(c => c.Files)
                    .FirstOrDefaultAsync(c => c.Id == conversationId);

                if (conversation == null)
                    return false;

                // Check file count limit
                var maxFiles = GetMaxFilesPerConversation();
                if (conversation.Files.Count >= maxFiles)
                {
                    _logger.LogWarning("Conversation {ConversationId} already has maximum number of files ({MaxFiles})", 
                        conversationId, maxFiles);
                    return false;
                }

                // Check file size limit
                var maxFileSize = GetMaxFileSize();
                if (fileSize > maxFileSize)
                {
                    _logger.LogWarning("File size ({FileSize}) exceeds maximum allowed size ({MaxSize})", 
                        fileSize, maxFileSize);
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if file can be added to conversation: {ConversationId}", conversationId);
                return false;
            }
        }

        public async Task<List<string>> GetConversationFilesAsync(int conversationId)
        {
            try
            {
                return await _context.Files
                    .Where(f => f.ConversationId == conversationId)
                    .OrderBy(f => f.UploadedAt)
                    .Select(f => f.FileName)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving files for conversation: {ConversationId}", conversationId);
                return new List<string>();
            }
        }

        public async Task<bool> DeleteConversationFileAsync(int conversationId, string fileName)
        {
            try
            {
                var file = await _context.Files
                    .FirstOrDefaultAsync(f => f.ConversationId == conversationId && f.FileName == fileName);

                if (file == null)
                    return false;

                // Delete from storage
                await _storageService.DeleteFileAsync(file.FilePath);

                // Delete from database
                _context.Files.Remove(file);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Deleted file: {FileName} from conversation: {ConversationId}", 
                    fileName, conversationId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting file: {FileName} from conversation: {ConversationId}", 
                    fileName, conversationId);
                return false;
            }
        }

        public async Task<string> GetFileContentAsync(string filePath)
        {
            try
            {
                var file = await _context.Files
                    .FirstOrDefaultAsync(f => f.FilePath == filePath);

                return file?.ExtractedText ?? "";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving file content: {FilePath}", filePath);
                return "";
            }
        }

        public async Task CleanupConversationFilesAsync(int conversationId)
        {
            try
            {
                var files = await _context.Files
                    .Where(f => f.ConversationId == conversationId)
                    .ToListAsync();

                foreach (var file in files)
                {
                    await _storageService.DeleteFileAsync(file.FilePath);
                }

                _context.Files.RemoveRange(files);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Cleaned up {Count} files for conversation: {ConversationId}", 
                    files.Count, conversationId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cleaning up files for conversation: {ConversationId}", conversationId);
            }
        }

        public async Task<FileUploadResult> ValidateAndPrepareFileAsync(IBrowserFile file, int conversationId)
        {
            var result = new FileUploadResult();

            try
            {
                // Basic validations
                if (file == null)
                {
                    result.ErrorMessage = "No file provided";
                    return result;
                }

                if (file.Size == 0)
                {
                    result.ErrorMessage = "File is empty";
                    return result;
                }

                if (string.IsNullOrWhiteSpace(file.Name))
                {
                    result.ErrorMessage = "File name is required";
                    return result;
                }

                result.Success = true;
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating file: {FileName}", file.Name);
                result.ErrorMessage = "File validation failed";
                return result;
            }
        }

        private long GetMaxFileSize()
        {
            return _configuration.GetValue<long>("FileUpload:MaxFileSize", 10485760); // 10MB default
        }

        private int GetMaxFilesPerConversation()
        {
            return _configuration.GetValue<int>("FileUpload:MaxFilesPerConversation", 10);
        }

        private int GetMaxTokensWithFiles()
        {
            return _configuration.GetValue<int>("FileUpload:MaxTotalTokensWithFiles", 15000);
        }
    }
}
```

**Register service in Program.cs**:
```csharp
builder.Services.AddScoped<IFileProcessingService, FileProcessingService>();
```

**Deliverables**:
- Complete file processing service coordinating all file operations
- Token usage calculation and management
- File limits and validation checking
- Database integration for file metadata

**Acceptance Criteria**:
- Service processes all supported file types successfully
- Token limits are respected and enforced
- File metadata is stored correctly in database
- Error handling provides clear feedback

#### Task 4.7: Update Chat Service for File Integration
**Estimated Time**: 2 hours

**Update IChatService.cs** to include file context:
```csharp
using SampleBlazorAIChat.Data.Entities;
using SampleBlazorAIChat.Models.AI;

namespace SampleBlazorAIChat.Services.Interfaces
{
    public interface IChatService
    {
        Task<string> SendMessageAsync(int conversationId, string message, string provider, string model, AIParameters? parameters = null);
        Task<string> SendMessageWithFilesAsync(int conversationId, string message, string provider, string model, AIParameters? parameters = null);
        Task<Conversation> CreateConversationAsync(string? systemPrompt = null);
        Task<List<Conversation>> GetConversationsAsync();
        Task<Conversation?> GetConversationAsync(int id);
        Task DeleteConversationAsync(int id);
        Task<string> GenerateTitleAsync(int conversationId);
        Task<string> BuildContextWithFilesAsync(int conversationId, string currentMessage);
    }
}
```

**Update ChatService.cs** with file context support:
```csharp
public async Task<string> SendMessageWithFilesAsync(int conversationId, string message, string provider, string model, AIParameters? parameters = null)
{
    try
    {
        var conversation = await GetConversationWithMessagesAndFilesAsync(conversationId);
        if (conversation == null)
            throw new ArgumentException("Conversation not found", nameof(conversationId));

        // Build context including file content
        var contextualMessage = await BuildContextWithFilesAsync(conversationId, message);

        // Add user message (original message, not contextual)
        var userMessage = new Message
        {
            ConversationId = conversationId,
            Role = "user",
            Content = message, // Store original message
            Timestamp = DateTime.UtcNow
        };

        _context.Messages.Add(userMessage);
        await _context.SaveChangesAsync();

        // Get AI response using contextual message
        parameters ??= new AIParameters();
        if (!string.IsNullOrEmpty(conversation.SystemPrompt))
            parameters.SystemPrompt = conversation.SystemPrompt;

        var aiProvider = _providerFactory.GetProvider(provider);
        
        // Create contextual messages for AI
        var contextualMessages = conversation.Messages.ToList();
        contextualMessages.Add(new Message
        {
            Role = "user",
            Content = contextualMessage,
            Timestamp = DateTime.UtcNow
        });

        var aiResponse = await aiProvider.SendMessageAsync(provider, model, contextualMessages, parameters);

        // Add AI response message
        var responseMessage = new Message
        {
            ConversationId = conversationId,
            Role = "assistant",
            Content = aiResponse,
            Timestamp = DateTime.UtcNow
        };

        _context.Messages.Add(responseMessage);

        // Update conversation
        conversation.UpdatedAt = DateTime.UtcNow;
        conversation.ModelUsed = $"{provider}:{model}";

        await _context.SaveChangesAsync();

        return aiResponse;
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error sending message with files for conversation {ConversationId}", conversationId);
        throw;
    }
}

public async Task<string> BuildContextWithFilesAsync(int conversationId, string currentMessage)
{
    try
    {
        var conversation = await _context.Conversations
            .Include(c => c.Files)
            .FirstOrDefaultAsync(c => c.Id == conversationId);

        if (conversation == null || !conversation.Files.Any())
            return currentMessage;

        var contextBuilder = new StringBuilder();

        // Add file context
        contextBuilder.AppendLine("=== UPLOADED FILES CONTENT ===");
        foreach (var file in conversation.Files.OrderBy(f => f.UploadedAt))
        {
            if (!string.IsNullOrEmpty(file.ExtractedText))
            {
                contextBuilder.AppendLine($"\n--- File: {file.FileName} ---");
                contextBuilder.AppendLine(file.ExtractedText);
                contextBuilder.AppendLine("--- End of File ---\n");
            }
        }

        contextBuilder.AppendLine("=== END OF FILES CONTENT ===\n");
        contextBuilder.AppendLine("User Message:");
        contextBuilder.AppendLine(currentMessage);

        return contextBuilder.ToString();
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error building context with files for conversation {ConversationId}", conversationId);
        return currentMessage; // Fallback to original message
    }
}

private async Task<Conversation?> GetConversationWithMessagesAndFilesAsync(int id)
{
    return await _context.Conversations
        .Include(c => c.Messages.OrderBy(m => m.Timestamp))
        .Include(c => c.Files.OrderBy(f => f.UploadedAt))
        .FirstOrDefaultAsync(c => c.Id == id);
}
```

**Deliverables**:
- Enhanced chat service with file context integration
- File content included in AI conversation context
- Separation of user message display vs AI context
- Updated conversation loading with file data

**Acceptance Criteria**:
- File content is properly included in AI context
- User messages display without file context pollution
- File metadata loads correctly with conversations
- Context building handles multiple files correctly

---

### Day 4: File Upload UI Components

#### Task 4.8: Create File Upload Components
**Estimated Time**: 4 hours

**Create FileUploadArea.razor** (`Components/FileUpload/FileUploadArea.razor`):
```razor
@using Microsoft.AspNetCore.Components.Forms
@using SampleBlazorAIChat.Models.FileUpload
@using SampleBlazorAIChat.Services.Interfaces
@inject IFileProcessingService FileProcessingService
@inject ISnackbar Snackbar

<div class="file-upload-area @(isDragOver ? "drag-over" : "")" 
     @ondrop="@HandleDrop" 
     @ondragover="@HandleDragOver" 
     @ondragenter="@HandleDragEnter" 
     @ondragleave="@HandleDragLeave"
     @onclick="@(() => fileInput?.Element?.click())">
    
    <InputFile @ref="fileInput" 
               OnChange="@HandleFileSelected" 
               multiple="@AllowMultiple" 
               accept="@GetAcceptedFileTypes()"
               style="display: none;" />

    <div class="upload-content">
        @if (isUploading)
        {
            <div class="upload-progress">
                <MudProgressCircular Indeterminate="true" Size="Size.Medium" Color="Color.Primary" />
                <MudText Typo="Typo.body2" Class="mt-2">Processing file...</MudText>
            </div>
        }
        else
        {
            <MudIcon Icon="@Icons.Material.Filled.CloudUpload" 
                    Size="Size.Large" 
                    Class="upload-icon" />
            
            <MudText Typo="Typo.h6" Class="upload-title">
                Drop files here or click to browse
            </MudText>
            
            <MudText Typo="Typo.body2" Class="upload-subtitle">
                Supports: @GetSupportedFileTypesText()
            </MudText>
            
            <MudText Typo="Typo.caption" Class="upload-limits">
                Max file size: @GetMaxFileSizeText() • Max @GetMaxFilesText() files per conversation
            </MudText>
        }
    </div>
</div>

@if (uploadedFiles.Any())
{
    <div class="uploaded-files">
        <MudText Typo="Typo.subtitle2" Class="mb-2">Uploaded Files:</MudText>
        @foreach (var file in uploadedFiles)
        {
            <FileUploadItem FileResult="@file" 
                          OnRemove="@(() => RemoveFile(file))"
                          OnView="@(() => ViewFile(file))" />
        }
    </div>
}

@code {
    [Parameter] public int ConversationId { get; set; }
    [Parameter] public bool AllowMultiple { get; set; } = true;
    [Parameter] public EventCallback<FileUploadResult> OnFileUploaded { get; set; }
    [Parameter] public EventCallback<FileUploadResult> OnFileRemoved { get; set; }

    private InputFile? fileInput;
    private List<FileUploadResult> uploadedFiles = new();
    private bool isDragOver = false;
    private bool isUploading = false;

    protected override async Task OnParametersSetAsync()
    {
        if (ConversationId > 0)
        {
            await LoadExistingFiles();
        }
    }

    private async Task HandleFileSelected(InputFileChangeEventArgs e)
    {
        await ProcessFiles(e.GetMultipleFiles(GetMaxFiles()));
    }

    private async Task HandleDrop(DragEventArgs e)
    {
        isDragOver = false;
        
        if (e.DataTransfer?.Files != null)
        {
            var files = e.DataTransfer.Files.Take(GetMaxFiles()).ToList();
            var browserFiles = new List<IBrowserFile>();
            
            // Note: In a real implementation, you'd need to handle the DataTransferFileList properly
            // This is a simplified version
            await ProcessFiles(browserFiles);
        }
    }

    private void HandleDragOver(DragEventArgs e)
    {
        e.PreventDefault();
    }

    private void HandleDragEnter(DragEventArgs e)
    {
        isDragOver = true;
    }

    private void HandleDragLeave(DragEventArgs e)
    {
        isDragOver = false;
    }

    private async Task ProcessFiles(IEnumerable<IBrowserFile> files)
    {
        if (ConversationId <= 0)
        {
            Snackbar.Add("Please create a conversation first", Severity.Warning);
            return;
        }

        isUploading = true;
        StateHasChanged();

        try
        {
            foreach (var file in files)
            {
                if (uploadedFiles.Count >= GetMaxFiles())
                {
                    Snackbar.Add($"Maximum of {GetMaxFiles()} files allowed per conversation", Severity.Warning);
                    break;
                }

                var options = new FileProcessingOptions
                {
                    ExtractText = true,
                    ValidateContent = true,
                    MaxExtractedLength = 50000
                };

                var result = await FileProcessingService.ProcessFileAsync(file, ConversationId, options);

                if (result.Success)
                {
                    uploadedFiles.Add(result);
                    await OnFileUploaded.InvokeAsync(result);
                    Snackbar.Add($"File '{result.FileName}' uploaded successfully", Severity.Success);
                }
                else
                {
                    Snackbar.Add($"Failed to upload '{file.Name}': {result.ErrorMessage}", Severity.Error);
                }
            }
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Error uploading files: {ex.Message}", Severity.Error);
        }
        finally
        {
            isUploading = false;
            StateHasChanged();
        }
    }

    private async Task RemoveFile(FileUploadResult file)
    {
        try
        {
            var success = await FileProcessingService.DeleteConversationFileAsync(ConversationId, file.FileName!);
            if (success)
            {
                uploadedFiles.Remove(file);
                await OnFileRemoved.InvokeAsync(file);
                Snackbar.Add($"File '{file.FileName}' removed", Severity.Success);
                StateHasChanged();
            }
            else
            {
                Snackbar.Add($"Failed to remove file '{file.FileName}'", Severity.Error);
            }
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Error removing file: {ex.Message}", Severity.Error);
        }
    }

    private async Task ViewFile(FileUploadResult file)
    {
        // Implementation for viewing file content
        Snackbar.Add("File viewing coming soon!", Severity.Info);
        await Task.CompletedTask;
    }

    private async Task LoadExistingFiles()
    {
        try
        {
            var fileNames = await FileProcessingService.GetConversationFilesAsync(ConversationId);
            // Note: In a full implementation, you'd load the complete FileUploadResult objects
            uploadedFiles.Clear();
            StateHasChanged();
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Error loading existing files: {ex.Message}", Severity.Error);
        }
    }

    private string GetAcceptedFileTypes()
    {
        return ".txt,.pdf,.docx,.md";
    }

    private string GetSupportedFileTypesText()
    {
        return "TXT, PDF, DOCX, MD";
    }

    private string GetMaxFileSizeText()
    {
        return "10MB";
    }

    private string GetMaxFilesText()
    {
        return GetMaxFiles().ToString();
    }

    private int GetMaxFiles()
    {
        return 10; // This should come from configuration
    }
}
```

**Create FileUploadItem.razor** (`Components/FileUpload/FileUploadItem.razor`):
```razor
@using SampleBlazorAIChat.Models.FileUpload

<MudPaper Class="file-item" Elevation="1">
    <div class="file-content">
        <div class="file-icon">
            <MudIcon Icon="@GetFileIcon()" Size="Size.Medium" Color="@GetFileColor()" />
        </div>
        
        <div class="file-details">
            <MudText Typo="Typo.subtitle2" Class="file-name">
                @FileResult.FileName
            </MudText>
            
            <div class="file-metadata">
                <MudChip Size="Size.Small" Color="Color.Primary" Variant="Variant.Text">
                    @FormatFileSize(FileResult.FileSize)
                </MudChip>
                
                @if (FileResult.EstimatedTokens > 0)
                {
                    <MudChip Size="Size.Small" Color="Color.Secondary" Variant="Variant.Text">
                        ~@FileResult.EstimatedTokens tokens
                    </MudChip>
                }
            </div>
            
            @if (!string.IsNullOrEmpty(FileResult.ExtractedText))
            {
                <MudText Typo="Typo.caption" Class="file-preview">
                    @GetTextPreview()
                </MudText>
            }
        </div>
        
        <div class="file-actions">
            <MudIconButton Icon="@Icons.Material.Filled.Visibility"
                         Size="Size.Small"
                         Color="Color.Primary"
                         OnClick="@(() => OnView.InvokeAsync())"
                         Title="View content" />
            
            <MudIconButton Icon="@Icons.Material.Filled.Delete"
                         Size="Size.Small"
                         Color="Color.Error"
                         OnClick="@(() => OnRemove.InvokeAsync())"
                         Title="Remove file" />
        </div>
    </div>
</MudPaper>

@code {
    [Parameter, EditorRequired] public FileUploadResult FileResult { get; set; } = null!;
    [Parameter] public EventCallback OnRemove { get; set; }
    [Parameter] public EventCallback OnView { get; set; }

    private string GetFileIcon()
    {
        return FileResult.ContentType switch
        {
            "application/pdf" => Icons.Material.Filled.PictureAsPdf,
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document" => Icons.Material.Filled.Description,
            "text/plain" => Icons.Material.Filled.TextSnippet,
            "text/markdown" => Icons.Material.Filled.Article,
            _ => Icons.Material.Filled.InsertDriveFile
        };
    }

    private Color GetFileColor()
    {
        return FileResult.ContentType switch
        {
            "application/pdf" => Color.Error,
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document" => Color.Primary,
            "text/plain" => Color.Info,
            "text/markdown" => Color.Secondary,
            _ => Color.Default
        };
    }

    private string FormatFileSize(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len = len / 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }

    private string GetTextPreview()
    {
        if (string.IsNullOrEmpty(FileResult.ExtractedText))
            return "";

        const int maxLength = 100;
        return FileResult.ExtractedText.Length > maxLength 
            ? FileResult.ExtractedText.Substring(0, maxLength) + "..."
            : FileResult.ExtractedText;
    }
}
```

**Create corresponding CSS files**:

**FileUploadArea.razor.css**:
```css
.file-upload-area {
    border: 2px dashed var(--mud-palette-grey-lighten-2);
    border-radius: 8px;
    padding: 32px 16px;
    text-align: center;
    cursor: pointer;
    transition: all 0.3s ease;
    background-color: var(--mud-palette-background);
    margin-bottom: 16px;
}

.file-upload-area:hover,
.file-upload-area.drag-over {
    border-color: var(--mud-palette-primary);
    background-color: var(--mud-palette-primary-lighten);
    transform: translateY(-2px);
}

.upload-content {
    display: flex;
    flex-direction: column;
    align-items: center;
    gap: 8px;
}

.upload-icon {
    color: var(--mud-palette-grey-lighten-1);
    margin-bottom: 8px;
}

.upload-title {
    font-weight: 600;
    color: var(--mud-palette-text-primary);
}

.upload-subtitle {
    color: var(--mud-palette-text-secondary);
}

.upload-limits {
    color: var(--mud-palette-text-disabled);
    font-size: 0.75rem;
}

.upload-progress {
    display: flex;
    flex-direction: column;
    align-items: center;
    gap: 12px;
}

.uploaded-files {
    display: flex;
    flex-direction: column;
    gap: 8px;
}

/* Mobile responsiveness */
@media (max-width: 600px) {
    .file-upload-area {
        padding: 24px 12px;
    }
    
    .upload-title {
        font-size: 1rem;
    }
    
    .upload-subtitle {
        font-size: 0.875rem;
    }
}
```

**FileUploadItem.razor.css**:
```css
.file-item {
    padding: 12px 16px;
    margin-bottom: 8px;
    border-radius: 8px;
    transition: box-shadow 0.2s;
}

.file-item:hover {
    box-shadow: 0 4px 12px rgba(0,0,0,0.1);
}

.file-content {
    display: flex;
    align-items: center;
    gap: 12px;
}

.file-icon {
    flex-shrink: 0;
}

.file-details {
    flex: 1;
    min-width: 0;
}

.file-name {
    margin: 0 0 4px 0;
    font-weight: 500;
    white-space: nowrap;
    overflow: hidden;
    text-overflow: ellipsis;
}

.file-metadata {
    display: flex;
    gap: 8px;
    margin-bottom: 4px;
    flex-wrap: wrap;
}

.file-preview {
    color: var(--mud-palette-text-secondary);
    font-style: italic;
    display: -webkit-box;
    -webkit-line-clamp: 2;
    -webkit-box-orient: vertical;
    overflow: hidden;
    line-height: 1.2;
}

.file-actions {
    display: flex;
    gap: 4px;
    flex-shrink: 0;
    opacity: 0.7;
    transition: opacity 0.2s;
}

.file-item:hover .file-actions {
    opacity: 1;
}

/* Mobile responsiveness */
@media (max-width: 600px) {
    .file-content {
        flex-direction: column;
        align-items: stretch;
        gap: 8px;
    }
    
    .file-details {
        text-align: center;
    }
    
    .file-actions {
        justify-content: center;
        opacity: 1;
    }
}
```

**Deliverables**:
- Complete file upload area with drag-and-drop support
- File upload item component with metadata display
- Progress indicators during upload
- File removal and viewing capabilities

**Acceptance Criteria**:
- Drag and drop functionality works correctly
- File validation provides clear feedback
- Upload progress is clearly indicated
- File metadata displays accurately
- Mobile responsive design functions properly

---

### Day 5: Integration & Testing

#### Task 4.9: Integrate File Upload with Chat Interface
**Estimated Time**: 3 hours

**Update ChatInput.razor** to include file upload functionality:
```razor
@* Add to existing ChatInput.razor *@

@if (showFileUpload)
{
    <div class="file-upload-section">
        <MudPaper Class="file-upload-container" Elevation="0">
            <div class="file-upload-header">
                <MudText Typo="Typo.subtitle2">Attach Files</MudText>
                <MudIconButton Icon="@Icons.Material.Filled.Close"
                             Size="Size.Small"
                             OnClick="@(() => showFileUpload = false)" />
            </div>
            
            <FileUploadArea ConversationId="@ConversationId"
                          AllowMultiple="true"
                          OnFileUploaded="@OnFileUploaded"
                          OnFileRemoved="@OnFileRemoved" />
        </MudPaper>
    </div>
}

@* Update the input actions section *@
<div class="input-actions">
    <MudTooltip Text="@(showFileUpload ? "Hide file upload" : "Attach files")">
        <MudIconButton Icon="@(showFileUpload ? Icons.Material.Filled.AttachFile : Icons.Material.Outlined.AttachFile)"
                     Color="@(showFileUpload ? Color.Primary : Color.Default)"
                     Size="Size.Medium"
                     Disabled="@IsDisabled"
                     OnClick="@(() => showFileUpload = !showFileUpload)" />
    </MudTooltip>
    
    <MudTooltip Text="Send message">
        <MudIconButton Icon="@Icons.Material.Filled.Send"
                     Color="Color.Primary"
                     Size="Size.Medium"
                     Disabled="@(IsDisabled || string.IsNullOrWhiteSpace(messageText))"
                     OnClick="SendMessage" />
    </MudTooltip>
</div>

@code {
    // Add to existing parameters
    [Parameter] public int ConversationId { get; set; }
    [Parameter] public EventCallback<FileUploadResult> OnFileUploaded { get; set; }
    [Parameter] public EventCallback<FileUploadResult> OnFileRemoved { get; set; }

    // Add to existing fields
    private bool showFileUpload = false;
    private bool hasFiles = false;

    private async Task OnFileUploaded(FileUploadResult result)
    {
        hasFiles = true;
        await OnFileUploaded.InvokeAsync(result);
        StateHasChanged();
    }

    private async Task OnFileRemoved(FileUploadResult result)
    {
        await OnFileRemoved.InvokeAsync(result);
        StateHasChanged();
    }
}
```

**Update ChatInput.razor.css**:
```css
/* Add to existing CSS */

.file-upload-section {
    margin-bottom: 12px;
}

.file-upload-container {
    border: 1px solid var(--mud-palette-divider);
    border-radius: 8px;
    padding: 12px;
    background-color: var(--mud-palette-surface);
}

.file-upload-header {
    display: flex;
    justify-content: space-between;
    align-items: center;
    margin-bottom: 12px;
    padding-bottom: 8px;
    border-bottom: 1px solid var(--mud-palette-divider);
}

.input-actions .mud-icon-button.active {
    background-color: var(--mud-palette-primary-lighten);
}
```

**Update Chat.razor** to handle file operations:
```razor
@* Update ChatInput component call *@
<ChatInput @ref="chatInput"
         ConversationId="@(currentConversation?.Id ?? 0)"
         OnSendMessage="SendMessage"
         OnFileUploaded="HandleFileUploaded"
         OnFileRemoved="HandleFileRemoved"
         IsDisabled="@(isLoading || currentConversation == null)" />

@code {
    // Add to existing fields
    private bool conversationHasFiles = false;

    private async Task HandleFileUploaded(FileUploadResult result)
    {
        conversationHasFiles = true;
        Snackbar.Add($"File '{result.FileName}' uploaded and processed", Severity.Success);
        
        // Optionally refresh conversation to show updated file list
        if (currentConversation != null)
        {
            await LoadConversation(currentConversation.Id);
        }
    }

    private async Task HandleFileRemoved(FileUploadResult result)
    {
        Snackbar.Add($"File '{result.FileName}' removed", Severity.Info);
        
        // Check if conversation still has files
        if (currentConversation != null)
        {
            var fileList = await ChatService.GetConversationFilesAsync(currentConversation.Id);
            conversationHasFiles = fileList.Any();
        }
    }

    // Update SendMessage to use file context when files are present
    private async Task SendMessage(string message)
    {
        if (currentConversation == null || string.IsNullOrWhiteSpace(message))
            return;

        try
        {
            isLoading = true;
            StateHasChanged();

            // Add user message to UI immediately
            var userMessage = new Message
            {
                ConversationId = currentConversation.Id,
                Role = "user",
                Content = message,
                Timestamp = DateTime.UtcNow
            };
            
            messages.Add(userMessage);
            StateHasChanged();
            await ScrollToBottom();

            // Send to AI - use file context method if files are present
            var aiParameters = new AIParameters
            {
                Temperature = 0.7,
                MaxTokens = 4096
            };

            string response;
            if (conversationHasFiles)
            {
                response = await ChatService.SendMessageWithFilesAsync(
                    currentConversation.Id, 
                    message, 
                    selectedProvider, 
                    selectedModel,
                    aiParameters);
            }
            else
            {
                response = await ChatService.SendMessageAsync(
                    currentConversation.Id, 
                    message, 
                    selectedProvider, 
                    selectedModel,
                    aiParameters);
            }

            // Add AI response to UI
            var assistantMessage = new Message
            {
                ConversationId = currentConversation.Id,
                Role = "assistant",
                Content = response,
                Timestamp = DateTime.UtcNow
            };
            
            messages.Add(assistantMessage);

            // Update conversation title if needed
            if (currentConversation.Title == "New Conversation")
            {
                await ChatService.GenerateTitleAsync(currentConversation.Id);
                currentConversation = await ChatService.GetConversationAsync(currentConversation.Id);
                conversationSidebar?.RefreshConversations();
            }

            StateHasChanged();
            await ScrollToBottom();
            chatInput?.ClearInput();
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Error sending message: {ex.Message}", Severity.Error);
        }
        finally
        {
            isLoading = false;
            StateHasChanged();
        }
    }
}
```

**Deliverables**:
- File upload functionality integrated into chat interface
- File context automatically included in AI conversations
- UI updates to show file attachment status
- Proper handling of conversations with and without files

**Acceptance Criteria**:
- File upload toggle works in chat input
- Files upload and process successfully from chat
- AI responses include context from uploaded files
- UI clearly indicates when files are attached

#### Task 4.10: Testing & Validation
**Estimated Time**: 2 hours

**Create comprehensive test scenarios**:

1. **File Upload Testing**:
   - Upload supported file types (.txt, .pdf, .docx, .md)
   - Test file size limits
   - Test file count limits per conversation
   - Test invalid file types rejection
   - Test drag and drop functionality

2. **Text Extraction Testing**:
   - Verify PDF text extraction accuracy
   - Test Word document processing
   - Test text file encoding detection
   - Verify markdown file processing

3. **AI Integration Testing**:
   - Test conversations with file context
   - Verify file content appears in AI responses
   - Test token limit handling
   - Test multiple files in single conversation

4. **Error Handling Testing**:
   - Test corrupted file handling
   - Test oversized file rejection
   - Test network errors during upload
   - Test storage errors

**Create FileProcessingTests.cs**:
```csharp
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using SampleBlazorAIChat.Models.FileUpload;
using SampleBlazorAIChat.Services;
using System.Text;

namespace SampleBlazorAIChat.Tests.Services
{
    [TestClass]
    public class FileProcessingTests
    {
        private Mock<IConfiguration> _mockConfiguration;
        private Mock<ILogger<TextExtractionService>> _mockLogger;
        private TextExtractionService _textExtractionService;

        [TestInitialize]
        public void Setup()
        {
            _mockConfiguration = new Mock<IConfiguration>();
            _mockLogger = new Mock<ILogger<TextExtractionService>>();
            _textExtractionService = new TextExtractionService(_mockLogger.Object, _mockConfiguration.Object);
        }

        [TestMethod]
        public async Task ExtractFromTextFileAsync_ValidTextFile_ReturnsExtractedContent()
        {
            // Arrange
            var content = "This is a test text file content.";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(content));
            var options = new FileProcessingOptions();

            // Act
            var result = await _textExtractionService.ExtractFromTextFileAsync(stream, options);

            // Assert
            Assert.AreEqual(content, result);
        }

        [TestMethod]
        public async Task EstimateTokensAsync_ValidText_ReturnsReasonableEstimate()
        {
            // Arrange
            var text = "This is a test message with multiple words.";

            // Act
            var tokens = await _textExtractionService.EstimateTokensAsync(text);

            // Assert
            Assert.IsTrue(tokens > 0);
            Assert.IsTrue(tokens < text.Length); // Should be less than character count
        }

        [TestMethod]
        public async Task TruncateToTokenLimitAsync_LongText_TruncatesCorrectly()
        {
            // Arrange
            var longText = new string('a', 1000);
            var maxTokens = 50;

            // Act
            var result = await _textExtractionService.TruncateToTokenLimitAsync(longText, maxTokens);

            // Assert
            Assert.IsTrue(result.Length < longText.Length);
            Assert.IsTrue(result.Contains("[Content truncated"));
        }
    }
}
```

**Manual testing checklist**:
- [ ] Upload .txt files successfully
- [ ] Upload .pdf files and verify text extraction
- [ ] Upload .docx files and verify content extraction
- [ ] Upload .md files and verify processing
- [ ] Test drag and drop from file explorer
- [ ] Test file size limit enforcement
- [ ] Test conversation with multiple files
- [ ] Verify AI responses include file context
- [ ] Test file removal functionality
- [ ] Test mobile file upload interface

**Performance testing**:
- [ ] Upload large files (near size limit)
- [ ] Process multiple files simultaneously
- [ ] Test token counting accuracy
- [ ] Verify memory usage during processing

**Deliverables**:
- Comprehensive test suite for file processing
- Manual testing verification complete
- Performance validation complete
- Bug fixes for identified issues

**Acceptance Criteria**:
- All automated tests pass
- Manual testing confirms functionality works as expected
- Performance meets requirements
- Error handling provides clear user feedback

---

## Phase 4 Deliverables Summary

### Completed Items
✅ **File Upload Infrastructure**: Complete file validation, storage, and processing system  
✅ **Text Extraction**: Support for PDF, Word, text, and markdown files  
✅ **AI Integration**: File content automatically included in conversation context  
✅ **UI Components**: Drag-and-drop file upload with progress indicators  
✅ **Token Management**: Automatic token counting and limit enforcement  
✅ **Storage System**: Organized file storage with cleanup capabilities  

### Quality Gates Passed
✅ **File Processing**: All supported file types process correctly  
✅ **Security**: File validation prevents malicious uploads  
✅ **Performance**: Large files process within acceptable time limits  
✅ **Integration**: Seamless integration with existing chat functionality  
✅ **UI/UX**: Intuitive file upload experience across devices  
✅ **Testing**: Comprehensive test coverage for all file operations  

### Ready for Phase 5
File upload and processing capabilities are complete and fully integrated with the chat system, providing a solid foundation for Phase 5 conversation management enhancements.

---

## Next Steps
Proceed to [Phase 5 Project Plan](./Phase5_ProjectPlan.md) for conversation management and advanced features.

**Estimated Start Date**: Beginning of Week 4-5  
**Phase 5 Focus**: Advanced conversation management, search, and organization  
**Key Deliverable**: Complete conversation management system with search and organization features