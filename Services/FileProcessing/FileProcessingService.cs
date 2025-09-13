using Microsoft.AspNetCore.Components.Forms;
using Microsoft.EntityFrameworkCore;
using SampleBlazorAIChat.Data;
using SampleBlazorAIChat.Models;
using SampleBlazorAIChat.Models.FileUpload;
using SampleBlazorAIChat.Utilities;

namespace SampleBlazorAIChat.Services.FileProcessing;

public class FileProcessingService : IFileProcessingService
{
    private readonly IFileValidationService _validationService;
    private readonly ITextExtractionService _textExtractionService;
    private readonly IFileStorageService _storageService;
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<FileProcessingService> _logger;

    private readonly int _maxFilesPerConversation;
    private readonly int _maxTotalTokensWithFiles;

    public FileProcessingService(
        IFileValidationService validationService,
        ITextExtractionService textExtractionService,
        IFileStorageService storageService,
        ApplicationDbContext context,
        IConfiguration configuration,
        ILogger<FileProcessingService> logger)
    {
        _validationService = validationService;
        _textExtractionService = textExtractionService;
        _storageService = storageService;
        _context = context;
        _configuration = configuration;
        _logger = logger;

        _maxFilesPerConversation = _configuration.GetValue<int>("FileUpload:MaxFilesPerConversation", 10);
        _maxTotalTokensWithFiles = _configuration.GetValue<int>("FileUpload:MaxTotalTokensWithFiles", 15000);
    }

    public async Task<FileUploadResult> ProcessFileAsync(IBrowserFile file, int conversationId, FileProcessingOptions? options = null)
    {
        options ??= new FileProcessingOptions();

        try
        {
            _logger.LogInformation("Starting file processing for {FileName} in conversation {ConversationId}", file.Name, conversationId);

            var validationResult = await _validationService.ValidateFileAsync(file);
            if (!validationResult.IsValid)
            {
                return new FileUploadResult
                {
                    Success = false,
                    ErrorMessage = $"File validation failed: {string.Join(", ", validationResult.Errors)}",
                    FileName = file.Name
                };
            }

            if (!await CanAddFileToConversationAsync(conversationId, file.Size))
            {
                return new FileUploadResult
                {
                    Success = false,
                    ErrorMessage = "Cannot add file: conversation file limits exceeded",
                    FileName = file.Name
                };
            }

            var storageResult = await _storageService.StoreFileAsync(file, conversationId);
            if (!storageResult.Success)
            {
                return storageResult;
            }

            var conversationFile = await _context.Files
                .FirstAsync(f => f.FileName == storageResult.FileName && f.ConversationId == conversationId);

            if (options.ExtractText)
            {
                try
                {
                    using var fileStream = file.OpenReadStream(file.Size);
                    var extractedText = await _textExtractionService.ExtractTextAsync(
                        fileStream,
                        file.Name,
                        validationResult.DetectedMimeType ?? file.ContentType,
                        options);

                    if (!string.IsNullOrWhiteSpace(extractedText))
                    {
                        conversationFile.ExtractedText = extractedText;
                        await _context.SaveChangesAsync();

                        var estimatedTokens = _textExtractionService.EstimateTokenCount(extractedText);
                        storageResult.ExtractedText = extractedText;
                        storageResult.EstimatedTokens = estimatedTokens;

                        _logger.LogInformation("Extracted {TextLength} characters ({EstimatedTokens} tokens) from file {FileName}",
                            extractedText.Length, estimatedTokens, file.Name);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to extract text from file {FileName}, but file was stored successfully", file.Name);
                }
            }

            _logger.LogInformation("Successfully processed file {FileName} for conversation {ConversationId}", file.Name, conversationId);
            return storageResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process file {FileName} for conversation {ConversationId}", file.Name, conversationId);
            throw new FileProcessingException($"File processing failed: {ex.Message}", file.Name, "processing", ex);
        }
    }

    public async Task<FileUploadResult> ProcessFileAsync(Stream fileStream, string fileName, string contentType, int conversationId, FileProcessingOptions? options = null)
    {
        options ??= new FileProcessingOptions();

        try
        {
            _logger.LogInformation("Starting file processing for {FileName} in conversation {ConversationId}", fileName, conversationId);

            var validationResult = await _validationService.ValidateFileAsync(fileStream, fileName, contentType);
            if (!validationResult.IsValid)
            {
                return new FileUploadResult
                {
                    Success = false,
                    ErrorMessage = $"File validation failed: {string.Join(", ", validationResult.Errors)}",
                    FileName = fileName
                };
            }

            if (!await CanAddFileToConversationAsync(conversationId, fileStream.Length))
            {
                return new FileUploadResult
                {
                    Success = false,
                    ErrorMessage = "Cannot add file: conversation file limits exceeded",
                    FileName = fileName
                };
            }

            var storageResult = await _storageService.StoreFileAsync(fileStream, fileName, contentType, conversationId);
            if (!storageResult.Success)
            {
                return storageResult;
            }

            var conversationFile = await _context.Files
                .FirstAsync(f => f.FileName == storageResult.FileName && f.ConversationId == conversationId);

            if (options.ExtractText)
            {
                try
                {
                    var extractedText = await _textExtractionService.ExtractTextAsync(
                        fileStream,
                        fileName,
                        validationResult.DetectedMimeType ?? contentType,
                        options);

                    if (!string.IsNullOrWhiteSpace(extractedText))
                    {
                        conversationFile.ExtractedText = extractedText;
                        await _context.SaveChangesAsync();

                        var estimatedTokens = _textExtractionService.EstimateTokenCount(extractedText);
                        storageResult.ExtractedText = extractedText;
                        storageResult.EstimatedTokens = estimatedTokens;

                        _logger.LogInformation("Extracted {TextLength} characters ({EstimatedTokens} tokens) from file {FileName}",
                            extractedText.Length, estimatedTokens, fileName);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to extract text from file {FileName}, but file was stored successfully", fileName);
                }
            }

            _logger.LogInformation("Successfully processed file {FileName} for conversation {ConversationId}", fileName, conversationId);
            return storageResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process file {FileName} for conversation {ConversationId}", fileName, conversationId);
            throw new FileProcessingException($"File processing failed: {ex.Message}", fileName, "processing", ex);
        }
    }

    public async Task<List<ConversationFile>> GetFilesForConversationAsync(int conversationId)
    {
        return await _storageService.GetFilesForConversationAsync(conversationId);
    }

    public async Task<ConversationFile?> GetFileAsync(int fileId)
    {
        return await _storageService.GetFileAsync(fileId);
    }

    public async Task<bool> DeleteFileAsync(int fileId)
    {
        return await _storageService.DeleteFileAsync(fileId);
    }

    public async Task<TokenUsageInfo> CalculateTokenUsageAsync(int conversationId, string? additionalText = null)
    {
        var files = await GetFilesForConversationAsync(conversationId);
        var conversation = await _context.Conversations
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == conversationId);

        var fileTokens = files
            .Where(f => !string.IsNullOrWhiteSpace(f.ExtractedText))
            .Sum(f => _textExtractionService.EstimateTokenCount(f.ExtractedText!));

        var conversationHistoryTokens = conversation?.Messages
            .Sum(m => _textExtractionService.EstimateTokenCount(m.Content)) ?? 0;

        var currentMessageTokens = !string.IsNullOrWhiteSpace(additionalText)
            ? _textExtractionService.EstimateTokenCount(additionalText)
            : 0;

        var totalTokens = fileTokens + conversationHistoryTokens + currentMessageTokens;
        var isWithinLimits = totalTokens <= _maxTotalTokensWithFiles;

        return new TokenUsageInfo
        {
            CurrentMessageTokens = currentMessageTokens,
            FileTokens = fileTokens,
            ConversationHistoryTokens = conversationHistoryTokens,
            TotalTokens = totalTokens,
            MaxAllowedTokens = _maxTotalTokensWithFiles,
            IsWithinLimits = isWithinLimits,
            AvailableTokens = Math.Max(0, _maxTotalTokensWithFiles - totalTokens)
        };
    }

    public async Task<bool> CanAddFileToConversationAsync(int conversationId, long fileSize)
    {
        var files = await GetFilesForConversationAsync(conversationId);

        if (files.Count >= _maxFilesPerConversation)
        {
            _logger.LogWarning("Cannot add file to conversation {ConversationId}: max files limit ({MaxFiles}) reached",
                conversationId, _maxFilesPerConversation);
            return false;
        }

        var maxFileSize = _configuration.GetValue<long>("FileUpload:MaxFileSize", 10485760);
        if (fileSize > maxFileSize)
        {
            _logger.LogWarning("Cannot add file to conversation {ConversationId}: file size ({FileSize}) exceeds limit ({MaxFileSize})",
                conversationId, fileSize, maxFileSize);
            return false;
        }

        return true;
    }

    public async Task<Stream?> GetFileStreamAsync(int fileId)
    {
        return await _storageService.GetFileStreamAsync(fileId);
    }

    public async Task CleanupOldFilesAsync()
    {
        await _storageService.CleanupOldFilesAsync();
    }

    public async Task<FileValidationResult> ValidateFileAsync(IBrowserFile file)
    {
        return await _validationService.ValidateFileAsync(file);
    }

    public async Task<string?> ExtractTextFromFileAsync(int fileId, FileProcessingOptions? options = null)
    {
        var file = await GetFileAsync(fileId);
        if (file == null)
        {
            _logger.LogWarning("File with ID {FileId} not found", fileId);
            return null;
        }

        if (!string.IsNullOrWhiteSpace(file.ExtractedText))
        {
            return file.ExtractedText;
        }

        try
        {
            using var fileStream = await GetFileStreamAsync(fileId);
            if (fileStream == null)
            {
                _logger.LogWarning("Cannot open file stream for file ID {FileId}", fileId);
                return null;
            }

            var extractedText = await _textExtractionService.ExtractTextAsync(
                fileStream,
                file.OriginalFileName,
                file.ContentType,
                options);

            if (!string.IsNullOrWhiteSpace(extractedText))
            {
                file.ExtractedText = extractedText;
                await _context.SaveChangesAsync();
                _logger.LogInformation("Extracted and cached text for file {FileName} (ID: {FileId})", file.OriginalFileName, fileId);
            }

            return extractedText;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to extract text from file {FileName} (ID: {FileId})", file.OriginalFileName, fileId);
            return null;
        }
    }
}