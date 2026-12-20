using System.Globalization;
using Microsoft.AspNetCore.Components;
using Overtime.Data.Entities;
using Overtime.Data.Entities.Catalog;
using Overtime.Web.Services;

namespace Overtime.Web.Components.Pages;

public partial class Products
{
    [SupplyParameterFromQuery(Name = "cat")]
    public string? CatQuery { get; set; }

    [SupplyParameterFromQuery(Name = "brand")]
    public string? BrandQuery { get; set; }

    [SupplyParameterFromQuery(Name = "usage")]
    public string? UsageQuery { get; set; }
    private Services.Catalog.UsageService.Choice? _usage;

    private (string Value, string Label)[] _categoryOptions = [];

    private string _category = "all";
    private string _query = "";
    private string _sort = "default";
    private long? _minPrice;
    private long? _maxPrice;
    private bool _inStockOnly;
    private (long Min, long Max) _priceBounds;
    private List<Product> _products = [];
    private int _totalCount;
    private string _countText = "";
    private string? _brandSlug;
    private List<Brand> _allBrands = [];
    private int _requestId;
    private bool HasFilters => _usage != null || _category != "all" || _query.Length > 0 || _sort != "default"
        || _brandSlug != null || _inStockOnly || _minPrice.HasValue || _maxPrice.HasValue;

    private long PriceStep => (_priceBounds.Max - _priceBounds.Min) % 10000 == 0 ? 10000 : 1;
    private string MinPercent => FormatPercent(_minPrice ?? _priceBounds.Min);
    private string MaxPercent => FormatPercent(_maxPrice ?? _priceBounds.Max);

    private string FormatPercent(long value)
    {
        if (_priceBounds.Max <= _priceBounds.Min)
            return "0%";

        var pct = (double)(value - _priceBounds.Min) / (_priceBounds.Max - _priceBounds.Min) * 100;
        return pct.ToString("0.##", CultureInfo.InvariantCulture) + "%";
    }

    protected override async Task OnInitializedAsync()
    {
        var categories = await CategoryService.GetAllAsync();
        _categoryOptions = [("all", Localizer["Products_TabAll"].Value), .. categories.Select(c => (c.Slug, c.Name))];

        _totalCount = await ProductService.CountAllAsync();
        _priceBounds = await ProductService.GetPriceBoundsAsync();
        _allBrands = await BrandService.GetAllAsync();

    }

    protected override async Task OnParametersSetAsync()
    {
        _category = _categoryOptions.FirstOrDefault(t => t.Value == CatQuery).Value ?? "all";
        _brandSlug = _allBrands.FirstOrDefault(b => b.Slug == BrandQuery)?.Slug;
        _usage = int.TryParse(UsageQuery, out var id)
            ? (await UsageService.GetChoicesAsync()).FirstOrDefault(u => u.Id == id)
            : null;
        await Refresh();
    }

    private async Task Refresh()
    {
        var requestId = ++_requestId;
        var results = await ProductService.GetCatalogAsync(_category, _query, _sort, _minPrice, _maxPrice, _inStockOnly, _brandSlug, _usage?.Id);
        if (requestId != _requestId)
            return;

        _products = results;
        _countText = Localizer["Products_CountText", _products.Count.ToFa(), _totalCount.ToFa()].Value;
    }

    private async Task OnBrandChange(ChangeEventArgs e)
    {
        var value = e.Value?.ToString();
        _brandSlug = string.IsNullOrEmpty(value) ? null : value;
        await Refresh();
    }

    private async Task OnSearchInput(ChangeEventArgs e)
    {
        _query = e.Value?.ToString() ?? "";
        await Refresh();
    }

    private async Task OnSortChange(ChangeEventArgs e)
    {
        _sort = e.Value?.ToString() ?? "default";
        await Refresh();
    }

    private void OnMinRangeInput(long value) =>
        _minPrice = value <= _priceBounds.Min ? null : Math.Min(value, _maxPrice ?? _priceBounds.Max);

    private void OnMaxRangeInput(long value) =>
        _maxPrice = value >= _priceBounds.Max ? null : Math.Max(value, _minPrice ?? _priceBounds.Min);

    private async Task ResetPrice()
    {
        _minPrice = _maxPrice = null;
        await Refresh();
    }

    private async Task OnPriceRangeCommit() => await Refresh();

    private async Task OnInStockChange(ChangeEventArgs e)
    {
        _inStockOnly = e.Value is bool value && value;
        await Refresh();
    }

    private async Task ResetFilters()
    {
        _usage = null;
        _category = "all";
        _query = "";
        _sort = "default";
        _minPrice = null;
        _maxPrice = null;
        _inStockOnly = false;
        _brandSlug = null;
        await Refresh();
    }
}
