using Microsoft.AspNetCore.Components.Forms;
using Microsoft.EntityFrameworkCore;
using SampleBlazorAIChat.Data;
using SampleBlazorAIChat.Models;
using SampleBlazorAIChat.Models.FileUpload;
using SampleBlazorAIChat.Utilities;

namespace SampleBlazorAIChat.Services.FileProcessing;

public class FileStorageService : IFileStorageService
{
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<FileStorageService> _logger;
    private readonly string _storageBasePath;
    private readonly int _cleanupDays;

    public FileStorageService(
        ApplicationDbContext context,
        IConfiguration configuration,
        ILogger<FileStorageService> logger)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;

        _storageBasePath = _configuration.GetValue<string>("FileUpload:StoragePath", "uploads") ?? "uploads";
        _cleanupDays = _configuration.GetValue<int>("FileUpload:CleanupDays", 30);

        EnsureStorageDirectoryExists();
    }

    public async Task<FileUploadResult> StoreFileAsync(IBrowserFile file, int conversationId)
    {
        try
        {
            var fileName = GenerateUniqueFileName(file.Name);
            var filePath = Path.Combine(GetStorageDirectory(), fileName);

            using var fileStream = new FileStream(filePath, FileMode.Create);
            using var uploadStream = file.OpenReadStream(file.Size);
            await uploadStream.CopyToAsync(fileStream);

            var conversationFile = new ConversationFile
            {
                ConversationId = conversationId,
                FileName = fileName,
                OriginalFileName = file.Name,
                ContentType = file.ContentType,
                Size = file.Size,
                UploadedAt = DateTime.UtcNow
            };

            _context.Files.Add(conversationFile);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully stored file {FileName} for conversation {ConversationId}", fileName, conversationId);

            return new FileUploadResult
            {
                Success = true,
                FileName = fileName,
                FilePath = filePath,
                FileSize = file.Size,
                ContentType = file.ContentType
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to store file {FileName} for conversation {ConversationId}", file.Name, conversationId);
            throw new FileProcessingException($"Failed to store file: {ex.Message}", file.Name, "storage", ex);
        }
    }

    public async Task<FileUploadResult> StoreFileAsync(Stream fileStream, string fileName, string contentType, int conversationId)
    {
        try
        {
            var uniqueFileName = GenerateUniqueFileName(fileName);
            var filePath = Path.Combine(GetStorageDirectory(), uniqueFileName);

            using var outputStream = new FileStream(filePath, FileMode.Create);
            fileStream.Position = 0;
            await fileStream.CopyToAsync(outputStream);

            var conversationFile = new ConversationFile
            {
                ConversationId = conversationId,
                FileName = uniqueFileName,
                OriginalFileName = fileName,
                ContentType = contentType,
                Size = fileStream.Length,
                UploadedAt = DateTime.UtcNow
            };

            _context.Files.Add(conversationFile);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully stored file {FileName} for conversation {ConversationId}", uniqueFileName, conversationId);

            return new FileUploadResult
            {
                Success = true,
                FileName = uniqueFileName,
                FilePath = filePath,
                FileSize = fileStream.Length,
                ContentType = contentType
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to store file {FileName} for conversation {ConversationId}", fileName, conversationId);
            throw new FileProcessingException($"Failed to store file: {ex.Message}", fileName, "storage", ex);
        }
    }

    public async Task<bool> DeleteFileAsync(int fileId)
    {
        try
        {
            var file = await _context.Files.FindAsync(fileId);
            if (file == null)
            {
                _logger.LogWarning("File with ID {FileId} not found", fileId);
                return false;
            }

            var filePath = Path.Combine(GetStorageDirectory(), file.FileName);

            if (File.Exists(filePath))
            {
                File.Delete(filePath);
                _logger.LogInformation("Deleted physical file {FilePath}", filePath);
            }

            _context.Files.Remove(file);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully deleted file {FileName} (ID: {FileId})", file.FileName, fileId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete file with ID {FileId}", fileId);
            return false;
        }
    }

    public async Task<bool> DeleteFileAsync(string filePath)
    {
        try
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
                _logger.LogInformation("Deleted physical file {FilePath}", filePath);
                return true;
            }

            _logger.LogWarning("File not found at path {FilePath}", filePath);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete file at path {FilePath}", filePath);
            return false;
        }
    }

    public async Task<ConversationFile?> GetFileAsync(int fileId)
    {
        return await _context.Files
            .Include(f => f.Conversation)
            .FirstOrDefaultAsync(f => f.Id == fileId);
    }

    public async Task<List<ConversationFile>> GetFilesForConversationAsync(int conversationId)
    {
        return await _context.Files
            .Where(f => f.ConversationId == conversationId)
            .OrderBy(f => f.UploadedAt)
            .ToListAsync();
    }

    public async Task<Stream?> GetFileStreamAsync(int fileId)
    {
        var file = await GetFileAsync(fileId);
        if (file == null)
            return null;

        var filePath = Path.Combine(GetStorageDirectory(), file.FileName);
        return await GetFileStreamAsync(filePath);
    }

    public async Task<Stream?> GetFileStreamAsync(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
            {
                _logger.LogWarning("File not found at path {FilePath}", filePath);
                return null;
            }

            return new FileStream(filePath, FileMode.Open, FileAccess.Read);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to open file stream for {FilePath}", filePath);
            return null;
        }
    }

    public async Task CleanupOldFilesAsync()
    {
        try
        {
            var cutoffDate = DateTime.UtcNow.AddDays(-_cleanupDays);
            var oldFiles = await _context.Files
                .Where(f => f.UploadedAt < cutoffDate)
                .ToListAsync();

            var deletedCount = 0;
            foreach (var file in oldFiles)
            {
                var filePath = Path.Combine(GetStorageDirectory(), file.FileName);

                try
                {
                    if (File.Exists(filePath))
                    {
                        File.Delete(filePath);
                    }

                    _context.Files.Remove(file);
                    deletedCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to delete old file {FileName}", file.FileName);
                }
            }

            if (deletedCount > 0)
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("Cleaned up {DeletedCount} old files", deletedCount);
            }

            CleanupOrphanedPhysicalFiles();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during file cleanup");
        }
    }

    public string GenerateUniqueFileName(string originalFileName)
    {
        var extension = Path.GetExtension(originalFileName);
        var nameWithoutExtension = Path.GetFileNameWithoutExtension(originalFileName);

        var sanitizedName = string.Join("_", nameWithoutExtension.Split(Path.GetInvalidFileNameChars()));

        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var uniqueId = Guid.NewGuid().ToString("N")[..8];

        return $"{sanitizedName}_{timestamp}_{uniqueId}{extension}";
    }

    public string GetStorageDirectory()
    {
        return _storageBasePath;
    }

    private void EnsureStorageDirectoryExists()
    {
        try
        {
            if (!Directory.Exists(_storageBasePath))
            {
                Directory.CreateDirectory(_storageBasePath);
                _logger.LogInformation("Created storage directory: {StoragePath}", _storageBasePath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create storage directory: {StoragePath}", _storageBasePath);
            throw;
        }
    }

    private void CleanupOrphanedPhysicalFiles()
    {
        try
        {
            if (!Directory.Exists(_storageBasePath))
                return;

            var physicalFiles = Directory.GetFiles(_storageBasePath);
            var databaseFileNames = _context.Files
                .Select(f => f.FileName)
                .ToHashSet();

            var orphanedCount = 0;
            foreach (var physicalFile in physicalFiles)
            {
                var fileName = Path.GetFileName(physicalFile);
                if (!databaseFileNames.Contains(fileName))
                {
                    try
                    {
                        File.Delete(physicalFile);
                        orphanedCount++;
                        _logger.LogDebug("Deleted orphaned file: {FileName}", fileName);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to delete orphaned file: {FileName}", fileName);
                    }
                }
            }

            if (orphanedCount > 0)
            {
                _logger.LogInformation("Cleaned up {OrphanedCount} orphaned physical files", orphanedCount);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error during orphaned file cleanup");
        }
    }
}