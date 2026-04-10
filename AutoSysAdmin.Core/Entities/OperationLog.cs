using AutoSysAdmin.Core.Enums;

namespace AutoSysAdmin.Core.Entities;

public class OperationLog
{
    public int Id { get; set; }
        public OperationType OperationType { get; set; }
        public string Description { get; set; } = string.Empty;
        public string? TargetPath { get; set; }
        public bool IsSuccess { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
