using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using SampleBlazorAIChat.Models.FileUpload;
using SampleBlazorAIChat.Utilities;
using System.Text;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace SampleBlazorAIChat.Services.FileProcessing;

public class TextExtractionService : ITextExtractionService
{
    private readonly ILogger<TextExtractionService> _logger;
    private static readonly Dictionary<string, string> SupportedMimeTypes = new()
    {
        { "text/plain", "text" },
        { "text/markdown", "markdown" },
        { "application/pdf", "pdf" },
        { "application/vnd.openxmlformats-officedocument.wordprocessingml.document", "docx" }
    };

    public TextExtractionService(ILogger<TextExtractionService> logger)
    {
        _logger = logger;
    }

    public async Task<string> ExtractTextAsync(Stream fileStream, string fileName, string mimeType, FileProcessingOptions? options = null)
    {
        options ??= new FileProcessingOptions();

        try
        {
            if (!CanExtractText(mimeType))
            {
                throw new FileProcessingException($"Text extraction not supported for MIME type: {mimeType}", fileName, "text_extraction");
            }

            var originalPosition = fileStream.Position;
            fileStream.Position = 0;

            string extractedText = mimeType switch
            {
                "application/pdf" => await ExtractTextFromPdfAsync(fileStream, options),
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document" => await ExtractTextFromDocxAsync(fileStream, options),
                "text/markdown" => await ExtractTextFromMarkdownAsync(fileStream, options),
                "text/plain" => await ExtractTextFromPlainTextAsync(fileStream, options),
                _ => throw new FileProcessingException($"Unsupported MIME type for text extraction: {mimeType}", fileName, "text_extraction")
            };

            fileStream.Position = originalPosition;

            if (extractedText.Length > options.MaxExtractedLength)
            {
                extractedText = extractedText.Substring(0, options.MaxExtractedLength);
                _logger.LogInformation("Truncated extracted text for file {FileName} to {MaxLength} characters", fileName, options.MaxExtractedLength);
            }

            return extractedText;
        }
        catch (Exception ex) when (!(ex is FileProcessingException))
        {
            _logger.LogError(ex, "Failed to extract text from file {FileName} with MIME type {MimeType}", fileName, mimeType);
            throw new FileProcessingException($"Failed to extract text from file: {ex.Message}", fileName, "text_extraction", ex);
        }
    }

    public async Task<string> ExtractTextFromPdfAsync(Stream fileStream, FileProcessingOptions? options = null)
    {
        options ??= new FileProcessingOptions();

        try
        {
            using var document = PdfDocument.Open(fileStream);
            var text = new StringBuilder();

            foreach (var page in document.GetPages())
            {
                var pageText = page.Text;
                if (!string.IsNullOrWhiteSpace(pageText))
                {
                    if (options.PreserveFormatting)
                    {
                        text.AppendLine(pageText);
                        text.AppendLine(); // Add extra line break between pages
                    }
                    else
                    {
                        text.AppendLine(CleanText(pageText));
                    }
                }
            }

            return text.ToString().Trim();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting text from PDF");
            throw new FileProcessingException("Failed to extract text from PDF file", "", "pdf_extraction", ex);
        }
    }

    public async Task<string> ExtractTextFromDocxAsync(Stream fileStream, FileProcessingOptions? options = null)
    {
        options ??= new FileProcessingOptions();

        try
        {
            using var document = WordprocessingDocument.Open(fileStream, false);
            var body = document.MainDocumentPart?.Document?.Body;

            if (body == null)
                return string.Empty;

            var text = new StringBuilder();

            foreach (var paragraph in body.Descendants<Paragraph>())
            {
                var paragraphText = paragraph.InnerText;
                if (!string.IsNullOrWhiteSpace(paragraphText))
                {
                    if (options.PreserveFormatting)
                    {
                        text.AppendLine(paragraphText);
                    }
                    else
                    {
                        text.AppendLine(CleanText(paragraphText));
                    }
                }
            }

            return text.ToString().Trim();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting text from DOCX");
            throw new FileProcessingException("Failed to extract text from DOCX file", "", "docx_extraction", ex);
        }
    }

    public async Task<string> ExtractTextFromMarkdownAsync(Stream fileStream, FileProcessingOptions? options = null)
    {
        options ??= new FileProcessingOptions();

        try
        {
            using var reader = new StreamReader(fileStream, Encoding.UTF8);
            var content = await reader.ReadToEndAsync();

            if (options.PreserveFormatting)
            {
                return content;
            }

            var cleaned = Regex.Replace(content, @"```[\s\S]*?```", ""); // Remove code blocks
            cleaned = Regex.Replace(cleaned, @"`[^`]+`", ""); // Remove inline code
            cleaned = Regex.Replace(cleaned, @"!\[.*?\]\(.*?\)", ""); // Remove images
            cleaned = Regex.Replace(cleaned, @"\[([^\]]+)\]\([^\)]+\)", "$1"); // Convert links to text
            cleaned = Regex.Replace(cleaned, @"^#{1,6}\s*", "", RegexOptions.Multiline); // Remove headers
            cleaned = Regex.Replace(cleaned, @"^\s*[-*+]\s*", "", RegexOptions.Multiline); // Remove list markers
            cleaned = Regex.Replace(cleaned, @"^\s*\d+\.\s*", "", RegexOptions.Multiline); // Remove numbered list markers
            cleaned = Regex.Replace(cleaned, @"^\s*>\s*", "", RegexOptions.Multiline); // Remove blockquotes

            return CleanText(cleaned);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting text from Markdown");
            throw new FileProcessingException("Failed to extract text from Markdown file", "", "markdown_extraction", ex);
        }
    }

    public async Task<string> ExtractTextFromPlainTextAsync(Stream fileStream, FileProcessingOptions? options = null)
    {
        options ??= new FileProcessingOptions();

        try
        {
            using var reader = new StreamReader(fileStream, Encoding.UTF8);
            var content = await reader.ReadToEndAsync();

            return options.PreserveFormatting ? content : CleanText(content);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting text from plain text file");
            throw new FileProcessingException("Failed to extract text from plain text file", "", "text_extraction", ex);
        }
    }

    public int EstimateTokenCount(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 0;

        var words = text.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

        return (int)Math.Ceiling(words.Length * 1.3);
    }

    public bool CanExtractText(string mimeType)
    {
        return SupportedMimeTypes.ContainsKey(mimeType);
    }

    private static string CleanText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        text = Regex.Replace(text, @"\s+", " ");
        text = Regex.Replace(text, @"[\r\n]+", "\n");

        return text.Trim();
    }
}