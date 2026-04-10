using AutoSysAdmin.Core.Enums;

namespace AutoSysAdmin.Core.Entities;

public class ScheduledTask
{
    public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string CronExpression { get; set; } = string.Empty;
        public string ActionType { get; set; } = string.Empty;
        public string? Parameters { get; set; }
        public AutoSysAdmin.Core.Enums.ScheduledTaskStatus Status { get; set; } = AutoSysAdmin.Core.Enums.ScheduledTaskStatus.Active;
        public string? HangfireJobId { get; set; }
        public DateTime? LastRunAt { get; set; }
        public DateTime? NextRunAt { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
