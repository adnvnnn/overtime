using Microsoft.EntityFrameworkCore;
using Overtime.Data;
using Overtime.Data.Entities.Catalog;

namespace Overtime.Web.Services.Catalog;

public class CategoryService(IDbContextFactory<AppDbContext> dbFactory)
{
    public async Task<List<Category>> GetAllAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Categories.OrderBy(c => c.DisplayOrder).ToListAsync();
    }
}
