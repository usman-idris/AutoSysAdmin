namespace AutoSysAdmin.Application.DTOs
{
    public class EncryptionResultDto
    {
        public bool IsSuccess { get; set; }
        public string OutputFileName { get; set; } = string.Empty;
        public string OutputRelativePath { get; set; } = string.Empty;
        public long OutputSizeBytes { get; set; }
        public string OperationKind { get; set; } = string.Empty;
        public string? ErrorMessage { get; set; }

        public string FormattedSize => OutputSizeBytes switch
        {
            < 1024 => $"{OutputSizeBytes} B",
            < 1_048_576 => $"{OutputSizeBytes / 1024.0:F1} KB",
            < 1_073_741_824 => $"{OutputSizeBytes / 1_048_576.0:F1} MB",
            _ => $"{OutputSizeBytes / 1_073_741_824.0:F1} GB"
        };
    }
}