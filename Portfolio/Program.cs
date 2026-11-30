
using Npgsql;
using portfolio.Data;
using portfolio.Models;
using portfolio.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{
    // Display-only properties (CourseCode, Images, ...) are not posted by forms
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
});

// =====================================
// DATABASE CONNECTION
// =====================================

var connectionString =
    builder.Configuration.GetConnectionString("Portfolio");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Connection string 'Portfolio' is missing. Configure it with User Secrets.");
}

builder.Services.AddSingleton(
    NpgsqlDataSource.Create(connectionString));

// =====================================
// REPOSITORIES
// =====================================

builder.Services.AddScoped<CourseRepository>();
builder.Services.AddScoped<ProjectRepository>();
builder.Services.AddScoped<AuthRepository>();

// Saves uploaded project photos to wwwroot/uploads
builder.Services.AddSingleton<ImageStorage>();

// =====================================
// PASSWORD HASHER
// =====================================

builder.Services.AddScoped<PasswordHasher<AppUser>>();

// =====================================
// COOKIE AUTHENTICATION
// =====================================

builder.Services
    .AddAuthentication(
        CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Auth/Login";

        options.LogoutPath = "/Auth/Logout";

        options.AccessDeniedPath = "/Auth/Login";

        options.Cookie.Name = "Portfolio.Auth";

        options.Cookie.HttpOnly = true;

        options.Cookie.SecurePolicy =
      CookieSecurePolicy.SameAsRequest;

        options.Cookie.SameSite =
            SameSiteMode.Lax;

        options.ExpireTimeSpan =
            TimeSpan.FromDays(1);

        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// =====================================
// DATABASE UPGRADE
// Brings an existing database up to date
// (courses now belong to a user). Does
// nothing when the database is current.
// =====================================

try
{
    await DatabaseUpgrade.RunAsync(
        app.Services.GetRequiredService<NpgsqlDataSource>(),
        app.Logger);
}
catch (Exception ex)
{
    // Do not stop the whole site because of this: say what is wrong and keep going.
    // (Pages that need the database will show an error until the connection string / tables are fixed.)
    app.Logger.LogError(ex,
        "Could not check or upgrade the database at start-up. Check the 'Portfolio' connection string " +
        "and run sql/schema.sql if the tables are missing.");
}

// =====================================
// MIDDLEWARE
// =====================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

// Friendly pages for 404, 403, ... instead of a blank browser error
app.UseStatusCodePagesWithReExecute("/Home/Status", "?code={0}");

app.UseRouting();

app.UseAuthentication();

app.UseAuthorization();

// =====================================
// DEFAULT ROUTE
// LOGIN IS THE FIRST PAGE
// =====================================

// /Home, /Courses and /Projects open their Index page
// (without this, the default action "Login" below would make them 404).
app.MapControllerRoute(
    name: "sections",
    pattern: "{controller:regex(^(Home|Courses|Projects)$)}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Auth}/{action=Login}/{id?}");

app.Run();
