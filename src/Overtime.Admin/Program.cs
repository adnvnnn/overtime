using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Overtime.Admin.Components;
using Overtime.Admin.Services;
using Overtime.Admin.Services.Auth;
using Overtime.Admin.Services.Catalog;
using Overtime.Admin.Services.Orders;
using Overtime.Admin.Services.Users;
using Overtime.Data;
using AdminBrandService = Overtime.Admin.Services.Catalog.AdminBrandService;
using AdminProductService = Overtime.Admin.Services.Catalog.AdminProductService;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddDbContextFactory<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<AdminProductService>();
builder.Services.AddScoped<AdminBrandService>();
builder.Services.AddScoped<AdminBannerService>();
builder.Services.AddScoped<AdminCategoryService>();
builder.Services.AddScoped<AdminUsageService>();
builder.Services.AddScoped<AdminOrderService>();
builder.Services.AddScoped<AdminCustomerService>();
builder.Services.AddScoped<AdminAccountService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "overtime_admin_auth";
        options.LoginPath = "/login";
        options.ExpireTimeSpan = TimeSpan.FromHours(12);
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});
builder.Services.AddCascadingAuthenticationState();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext();
    db.Database.Migrate();
    if (builder.Configuration.GetValue<bool>("DemoData:Enabled"))
        await DemoDataSeeder.SeedIfEmptyAsync(db);
    await AdminBootstrapper.SeedIfEmptyAsync(db, app.Configuration);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets().AllowAnonymous();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapPost("/logout", async (HttpContext context) =>
{
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.LocalRedirect("/login");
}).RequireAuthorization();

app.Run();
