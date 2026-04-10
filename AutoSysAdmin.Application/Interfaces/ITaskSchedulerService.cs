using AutoSysAdmin.Core.Entities;

namespace AutoSysAdmin.Application.Interfaces
{
    public interface ITaskSchedulerService
    {
        Task<ScheduledTask> CreateTaskAsync(ScheduledTask task);
        Task DeleteTaskAsync(int taskId);
        Task PauseTaskAsync(int taskId);
        Task ResumeTaskAsync(int taskId);
        Task<IEnumerable<ScheduledTask>> GetAllTasksAsync();
    }
}