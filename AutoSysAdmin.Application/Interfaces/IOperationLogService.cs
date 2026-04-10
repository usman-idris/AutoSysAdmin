using AutoSysAdmin.Core.Entities;
using AutoSysAdmin.Core.Enums;

namespace AutoSysAdmin.Application.Interfaces
{
    public interface IOperationLogService
    {
        Task LogAsync(OperationType type, string description,
                      string? targetPath = null,
                      bool isSuccess = true,
                      string? errorMessage = null);

        Task<IEnumerable<OperationLog>> GetAllAsync();
        Task<IEnumerable<OperationLog>> GetRecentAsync(int count);
    }
}