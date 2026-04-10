using AutoSysAdmin.Core.Entities;
using AutoSysAdmin.Core.Enums;

namespace AutoSysAdmin.Core.Interfaces.Repositories;

public interface IOperationLogRepository : IGenericRepository<OperationLog>
{
    Task<IEnumerable<OperationLog>> GetByTypeAsync(OperationType type);
    Task<IEnumerable<OperationLog>> GetRecentAsync(int count);
}
