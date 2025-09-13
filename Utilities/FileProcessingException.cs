namespace SampleBlazorAIChat.Utilities;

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