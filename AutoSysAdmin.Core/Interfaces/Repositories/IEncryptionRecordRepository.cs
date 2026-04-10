using AutoSysAdmin.Core.Entities;

namespace AutoSysAdmin.Core.Interfaces.Repositories;

public interface IEncryptionRecordRepository : IGenericRepository<EncryptionRecord>
{
    Task<IEnumerable<EncryptionRecord>> GetByOperationKindAsync(string kind);
}
