using AutoSysAdmin.Core.Entities;
using AutoSysAdmin.Core.Enums;

namespace AutoSysAdmin.Core.Interfaces.Repositories;

public interface IScheduledTaskRepository : IGenericRepository<ScheduledTask>
{
    Task<IEnumerable<ScheduledTask>> GetByStatusAsync(ScheduledTaskStatus status);
}
