using System.Globalization;
using System.Text.Json;

namespace Overtime.Web.Services.Users;

public sealed class IranLocations
{
    private record Region(int Id, string Name);
    private record City(string Name, int ProvinceId, int CountyId);
    private readonly Dictionary<string, string[]> _cities;
    public IEnumerable<string> Provinces => _cities.Keys;
    public IReadOnlyList<string> CitiesFor(string province) =>
        _cities.TryGetValue(province, out var cities) ? cities : [];

    public IranLocations(IWebHostEnvironment environment)
    {
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
        T[] Read<T>(string name)
        {
            using var file = File.OpenRead(Path.Combine(environment.ContentRootPath, "Resources", "Iran", name + ".json"));
            return JsonSerializer.Deserialize<T[]>(file, options)!;
        }

        var order = StringComparer.Create(CultureInfo.GetCultureInfo("fa-IR"), false);
        var counties = Read<Region>("counties").ToDictionary(x => x.Id, x => x.Name);
        var cities = Read<City>("cities-filtered").ToLookup(x => x.ProvinceId);
        _cities = Read<Region>("provinces").OrderBy(p => p.Name, order).ToDictionary(
            p => p.Name,
            p => cities[p.Id].GroupBy(c => c.Name)
                .SelectMany(group => group.Select(c => group.Count() == 1
                    ? c.Name : $"{c.Name} ({counties[c.CountyId]})"))
                .Order(order).ToArray());
    }
}
