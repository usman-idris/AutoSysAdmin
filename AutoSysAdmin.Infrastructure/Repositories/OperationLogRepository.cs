using AutoSysAdmin.Core.Entities;
using AutoSysAdmin.Core.Enums;
using AutoSysAdmin.Core.Interfaces.Repositories;
using AutoSysAdmin.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AutoSysAdmin.Infrastructure.Repositories;

public class OperationLogRepository : GenericRepository<OperationLog>, IOperationLogRepository
{
    public OperationLogRepository(AppDbContext context)
        : base(context) { }

    public async Task<IEnumerable<OperationLog>> GetByTypeAsync(OperationType type) =>
        await _dbSet
            .Where(x => x.OperationType == type)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

    public async Task<IEnumerable<OperationLog>> GetRecentAsync(int count) =>
        await _dbSet.OrderByDescending(x => x.CreatedAt).Take(count).ToListAsync();
}
