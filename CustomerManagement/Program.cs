using CustomerManagement.Components;
using CustomerManagement.Data;
using CustomerManagement.Components.Account;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Stripe;

var builder = WebApplication.CreateBuilder(args);

// Add Blazor services
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Customer database
builder.Services.AddDbContextFactory<CustomerDbContext>(
    options => options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

// Identity database
builder.Services.AddDbContext<IdentityApplicationDbContext>(
    options => options.UseSqlite(
        builder.Configuration.GetConnectionString(
            "IdentityApplicationDbContext")
    )
);

// Authentication and authorization
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<CustomerManagement.Services.LocalizationService>();
builder.Services.AddScoped<CustomerManagement.Services.FileUploadService>();

builder.Services.AddAuthorization();

builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<IdentityRedirectManager>();

builder.Services.AddScoped<IdentityRedirectManager>();

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = IdentityConstants.ApplicationScheme;
    options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
})
.AddIdentityCookies();

// Configure Identity and roles
builder.Services.AddIdentityCore<ApplicationUser>(
    options => options.SignIn.RequireConfirmedAccount = true)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<IdentityApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddSingleton<
    IEmailSender<ApplicationUser>,
    IdentityNoOpEmailSender>();
builder.Services.AddScoped<CustomerManagement.Services.CartService>();
StripeConfiguration.ApiKey = builder.Configuration["Stripe:SecretKey"];

var app = builder.Build();

// Configure HTTP pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapAdditionalIdentityEndpoints();

if (app.Environment.IsDevelopment())
{
    using (var scope = app.Services.CreateScope())
    {
        var idDb = scope.ServiceProvider.GetRequiredService<IdentityApplicationDbContext>();
        await idDb.Database.MigrateAsync();

        var shopFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<CustomerDbContext>>();
        using var shopDb = await shopFactory.CreateDbContextAsync();
        await shopDb.Database.MigrateAsync();

        await RoleSeeder.SeedRolesAsync(
            scope.ServiceProvider,
            app.Configuration);
    }
}

app.Run();



