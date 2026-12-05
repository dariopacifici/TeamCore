using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using TeamCore.Data;
using TeamCore.Services;

var builder = WebApplication.CreateBuilder(args);

// Persist DataProtection keys so sessions and antiforgery tokens survive restarts
var keysFolder = Path.Combine(builder.Environment.ContentRootPath, ".keys");
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(keysFolder))
    .SetApplicationName("TeamCore");

// Kestrel header limits
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestHeadersTotalSize = 64 * 1024;
});

// Add services to the container.
builder.Services.AddControllersWithViews();

// Database SQLite
var defaultDbPath = Path.Combine(builder.Environment.ContentRootPath, "teamcore.db");
var rawConn = builder.Configuration.GetConnectionString("DefaultConnection");
var connectionString = string.IsNullOrEmpty(rawConn) ? $"Data Source={defaultDbPath}" : rawConn;
builder.Services.AddDbContext<TeamCoreDbContext>(options =>
    options.UseSqlite(connectionString));

// Cookie Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
        options.Cookie.Name = "TeamCore_Auth";
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    });

builder.Services.AddAuthorization();

// Domain Services
builder.Services.AddScoped<IFinanceService, FinanceService>();
builder.Services.AddScoped<IAuditService, AuditService>();

var app = builder.Build();

// Auto-seed Database at startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TeamCoreDbContext>();
    await DbSeeder.SeedAsync(db);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

app.Run();
