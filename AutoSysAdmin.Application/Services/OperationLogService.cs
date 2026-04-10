using AutoSysAdmin.Application.Interfaces;
using AutoSysAdmin.Core.Entities;
using AutoSysAdmin.Core.Enums;
using AutoSysAdmin.Infrastructure.UnitOfWork;

namespace AutoSysAdmin.Application.Services
{
    public class OperationLogService : IOperationLogService
    {
        private readonly IUnitOfWork _uow;

        public OperationLogService(IUnitOfWork uow) => _uow = uow;

        public async Task LogAsync(OperationType type, string description,
            string? targetPath = null, bool isSuccess = true, string? errorMessage = null)
        {
            await _uow.OperationLogs.AddAsync(new OperationLog
            {
                OperationType = type,
                Description = description,
                TargetPath = targetPath,
                IsSuccess = isSuccess,
                ErrorMessage = errorMessage
            });
            await _uow.SaveChangesAsync();
        }

        public async Task<IEnumerable<OperationLog>> GetAllAsync()
            => await _uow.OperationLogs.GetAllAsync();

        public async Task<IEnumerable<OperationLog>> GetRecentAsync(int count)
            => await _uow.OperationLogs.GetRecentAsync(count);
    }
}