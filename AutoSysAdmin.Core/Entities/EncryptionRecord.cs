namespace AutoSysAdmin.Core.Entities;

public class EncryptionRecord
{
    public int Id { get; set; }
        public string OriginalFileName { get; set; } = string.Empty;
        public string OutputFileName { get; set; } = string.Empty;
        public string OperationKind { get; set; } = string.Empty; // "Encrypt" | "Decrypt" | "Archive"
        public long FileSizeBytes { get; set; }
        public bool IsSuccess { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
