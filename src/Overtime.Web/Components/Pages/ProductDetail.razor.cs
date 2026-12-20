using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using Overtime.Data.Entities;
using Overtime.Data.Entities.Catalog;
using Overtime.Web.Services;
using Overtime.Web.Services.Catalog;

namespace Overtime.Web.Components.Pages;

public partial class ProductDetail
{
    [Parameter]
    public string Slug { get; set; } = "";

    private bool _adding;
    private int QuantityLimit => Math.Min(10, Product?.Sizes
        .FirstOrDefault(s => s.Size == _selectedSize)?.StockQty ?? 1);

    private string? _loadedSlug;
    private Product? Product;
    private List<ProductImage> _images = [];
    private List<Product> _related = [];
    private int _activeIndex;
    private int? _selectedSize;
    private int _qty = 1;
    private bool _shake;

    private ElementReference _sliderRef;
    private DotNetObjectReference<ProductDetail>? _dotNetRef;
    private IJSObjectReference? _galleryHandle;
    private int? _galleryAttachedId;

    private List<ReviewLine> _reviews = [];
    private double _avgRating;
    private int _reviewCount;
    private int? _userId;
    private ReviewLine? _myReview;
    private int _formRating;
    private string _formComment = "";
    private bool _reviewSubmitting;

    [CascadingParameter]
    private Task<AuthenticationState> Authentication { get; set; } = default!;

    private string LoginUrl => $"/account/login?returnUrl={Uri.EscapeDataString($"/product/{Uri.EscapeDataString(Slug)}#reviews")}";

    private string CategoryLine => Product is null ? "" : string.Join(" · ",
        new[] { Product.Brand?.Name, string.Join("، ", Product.Categories.Select(c => c.Name)), string.Join("، ", Product.Usages.Select(u => u.Name)) }
            .Where(s => !string.IsNullOrEmpty(s)));

    private string SwatchVar => Product?.Swatch switch
    {
        "accent-2" => "--accent-2",
        "ink" => "--ink",
        _ => "--accent",
    };

    protected override async Task OnParametersSetAsync()
    {
        var state = Authentication;
        var user = (await state).User;
        if (state != Authentication) return;

        int? userId = user.Identity?.IsAuthenticated == true &&
            int.TryParse(user.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;
        if (_loadedSlug == Slug && _userId == userId) return;

        _userId = userId;
        _myReview = null;
        _formRating = 0;
        _formComment = "";
        _loadedSlug = Slug;

        var product = await ProductService.GetBySlugAsync(Slug);
        if (product is null)
        {
            Navigator.NavigateTo("/not-found");
            return;
        }

        Product = product;
        _images = product.Images.ToList();
        _activeIndex = 0;
        _selectedSize = null;
        _qty = 1;
        _shake = false;
        _related = await ProductService.GetRelatedAsync(product.Id, 3);

        await LoadReviews();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (Product is null || _galleryAttachedId == Product.Id)
            return;

        if (_galleryHandle is not null)
        {
            await _galleryHandle.InvokeVoidAsync("dispose");
            await _galleryHandle.DisposeAsync();
            _galleryHandle = null;
        }

        _dotNetRef ??= DotNetObjectReference.Create(this);
        _galleryHandle = await JS.InvokeAsync<IJSObjectReference>("overtimeGallery.attach", _sliderRef, _dotNetRef);
        _galleryAttachedId = Product.Id;
    }

    private void GoTo(int index)
    {
        if (_images.Count == 0)
            return;
        _activeIndex = ((index % _images.Count) + _images.Count) % _images.Count;
    }

    [JSInvokable]
    public void OnSwipe(int direction)
    {
        GoTo(_activeIndex + direction);
        StateHasChanged();
    }

    private void SelectSize(int size)
    {
        _selectedSize = size;
        _qty = Math.Min(_qty, QuantityLimit);
    }

    private void QtyInc() => _qty = Math.Min(QuantityLimit, _qty + 1);
    private void QtyDec() => _qty = Math.Max(1, _qty - 1);

    private async Task AddToCart()
    {
        if (Product is null)
            return;

        if (_selectedSize is null)
        {
            _shake = true;
            StateHasChanged();
            ToastService.ShowMessage(Localizer["PDP_SelectSizeFirst"].Value);
            await Task.Delay(400);
            _shake = false;
            StateHasChanged();
            return;
        }

        if (_adding) return;
        _adding = true;
        int added;
        try { added = await CartService.AddItemAsync(Product.Id, _selectedSize.Value, _qty); }
        finally { _adding = false; }
        if (added == 0)
        {
            ToastService.ShowMessage(Localizer["PDP_InsufficientStock"].Value);
            return;
        }

        ToastService.ShowMessage(added < _qty
            ? Localizer["PDP_PartialAdd", added.ToFa(), Product.Name].Value
            : Localizer["ProductCard_AddedToCart", Product.Name].Value);
    }

    private async Task LoadReviews()
    {
        if (Product is null)
            return;
        _reviews = await ReviewService.GetProductReviewsAsync(Product.Id);
        _reviewCount = _reviews.Count;
        _avgRating = _reviewCount == 0 ? 0 : _reviews.Average(r => r.Rating);

        if (_userId is int userId)
        {
            var productId = Product.Id;
            var review = await ReviewService.GetUserReviewAsync(productId, userId);
            if (_userId != userId || Product.Id != productId) return;
            _myReview = review;
            _formRating = 0;
            _formComment = "";
        }
    }

    private void SetFormRating(int rating) => _formRating = rating;

    private async Task SubmitReview()
    {
        if (Product is null || _userId is not int userId || _myReview is not null || _formRating < 1 || _reviewSubmitting)
            return;

        _reviewSubmitting = true;
        try
        {
            var added = await ReviewService.SubmitReviewAsync(Product.Id, userId, _formRating,
                string.IsNullOrWhiteSpace(_formComment) ? null : _formComment.Trim());
            await LoadReviews();
            ToastService.ShowMessage(Localizer[added ? "PDP_ReviewSubmitted" : "PDP_ReviewExists"].Value);
        }
        finally { _reviewSubmitting = false; }
    }

    private async Task CancelReview()
    {
        if (Product is null || _userId is not int userId || _reviewSubmitting ||
            _myReview is not { Status: ReviewStatus.Pending } review) return;

        _reviewSubmitting = true;
        try
        {
            var cancelled = await ReviewService.CancelPendingAsync(review.Id, Product.Id, userId);
            await LoadReviews();
            ToastService.ShowMessage(Localizer[cancelled ? "PDP_ReviewCancelled" : "PDP_ReviewChanged"].Value);
        }
        finally { _reviewSubmitting = false; }
    }

    public async ValueTask DisposeAsync()
    {
        if (_galleryHandle is not null)
        {
            try
            {
                await _galleryHandle.InvokeVoidAsync("dispose");
                await _galleryHandle.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // Circuit already torn down (e.g. page reload/navigation) — nothing to clean up client-side.
            }
        }
        _dotNetRef?.Dispose();
    }
}
