using AutoSysAdmin.Core.Entities;
using AutoSysAdmin.Core.Enums;
using AutoSysAdmin.Core.Interfaces.Repositories;
using AutoSysAdmin.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AutoSysAdmin.Infrastructure.Repositories;

public class ScheduledTaskRepository : GenericRepository<ScheduledTask>, IScheduledTaskRepository
{
    public ScheduledTaskRepository(AppDbContext context)
        : base(context) { }

    public async Task<IEnumerable<ScheduledTask>> GetByStatusAsync(ScheduledTaskStatus status) =>
        await _dbSet
            .Where(x => x.Status == status)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
}
