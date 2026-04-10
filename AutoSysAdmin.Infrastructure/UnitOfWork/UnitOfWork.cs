using AutoSysAdmin.Core.Interfaces.Repositories;
using AutoSysAdmin.Infrastructure.Data;
using AutoSysAdmin.Infrastructure.Repositories;

namespace AutoSysAdmin.Infrastructure.UnitOfWork;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;

    public IOperationLogRepository OperationLogs { get; private set; }
    public IScheduledTaskRepository ScheduledTasks { get; private set; }
    public IEncryptionRecordRepository EncryptionRecords { get; private set; }

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
        OperationLogs = new OperationLogRepository(context);
        ScheduledTasks = new ScheduledTaskRepository(context);
        EncryptionRecords = new EncryptionRecordRepository(context);
    }

    public async Task<int> SaveChangesAsync() => await _context.SaveChangesAsync();

    public void Dispose() => _context.Dispose();
}
