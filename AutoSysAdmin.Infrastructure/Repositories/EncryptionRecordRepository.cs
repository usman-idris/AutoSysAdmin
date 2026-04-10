using AutoSysAdmin.Core.Entities;
using AutoSysAdmin.Core.Interfaces.Repositories;
using AutoSysAdmin.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AutoSysAdmin.Infrastructure.Repositories;

public class EncryptionRecordRepository
    : GenericRepository<EncryptionRecord>,
        IEncryptionRecordRepository
{
    public EncryptionRecordRepository(AppDbContext context)
        : base(context) { }

    public async Task<IEnumerable<EncryptionRecord>> GetByOperationKindAsync(string kind) =>
        await _dbSet
            .Where(x => x.OperationKind == kind)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
}
