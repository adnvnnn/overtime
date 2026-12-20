using Microsoft.EntityFrameworkCore;
using Overtime.Data;
using Overtime.Data.Entities.Catalog;

namespace Overtime.Web.Services.Catalog;

public class UsageService(IDbContextFactory<AppDbContext> dbFactory)
{
    public sealed record Choice(int Id, string Name, int Count);

    public async Task<List<Choice>> GetChoicesAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Usages.Where(u => u.Products.Any())
            .OrderBy(u => u.DisplayOrder).ThenBy(u => u.Id)
            .Select(u => new Choice(u.Id, u.Name, u.Products.Count))
            .ToListAsync();
    }

    public async Task<List<Usage>> GetAllAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Usages.OrderBy(u => u.DisplayOrder).ToListAsync();
    }
}
