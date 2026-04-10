using AutoSysAdmin.Core.Interfaces.Repositories;

namespace AutoSysAdmin.Infrastructure.UnitOfWork;

public interface IUnitOfWork : IDisposable
{
    IOperationLogRepository OperationLogs { get; }
    IScheduledTaskRepository ScheduledTasks { get; }
    IEncryptionRecordRepository EncryptionRecords { get; }
    Task<int> SaveChangesAsync();
}
