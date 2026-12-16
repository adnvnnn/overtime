using Microsoft.EntityFrameworkCore;
using Overtime.Data;
using Overtime.Data.Entities.Catalog;

namespace Overtime.Web.Services.Catalog;

public class UsageService(IDbContextFactory<AppDbContext> dbFactory)
{
    public async Task<List<Usage>> GetAllAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Usages.OrderBy(u => u.DisplayOrder).ToListAsync();
    }
}
