using AutoSysAdmin.Application.Interfaces;
using AutoSysAdmin.Core.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace AutoSysAdmin.Application.Services
{
    public class TaskSchedulerService : ITaskSchedulerService
    {
        public Task<ScheduledTask> CreateTaskAsync(ScheduledTask task)
        {
            throw new NotImplementedException();
        }

        public Task DeleteTaskAsync(int taskId)
        {
            throw new NotImplementedException();
        }

        public Task<IEnumerable<ScheduledTask>> GetAllTasksAsync()
        {
            throw new NotImplementedException();
        }

        public Task PauseTaskAsync(int taskId)
        {
            throw new NotImplementedException();
        }

        public Task ResumeTaskAsync(int taskId)
        {
            throw new NotImplementedException();
        }
    }
}
