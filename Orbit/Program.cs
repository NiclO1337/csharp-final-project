using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Orbit;
using Orbit.Data;
using Orbit.Data.Seed;
using Orbit.Options;
using Orbit.Services;

var builder = WebApplication.CreateBuilder(args);

// Sends ILogger output to the App Service log files, so it shows in Log stream.
// Only active when running in Azure; never writes to blob storage unless Blob logging is turned on in the portal (keep it off: docs/DEPLOYMENT.md)
builder.Logging.AddAzureWebAppDiagnostics();

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    // Retry transient failures, e.g. while the free Azure SQL database wakes up from auto-pause
    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
    {
        // No email confirmation: accepted risk, see PROJECT_CONTEXT §9 (X6, X7)
        options.SignIn.RequireConfirmedAccount = false;

        // Identity's complexity rules (digit, upper, lower, symbol) stay on; only the length is stricter
        options.Password.RequiredLength = 8;

        // Identity's defaults, written out so the brute-force protection is visible
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    // AddDefaultIdentity has no roles by default; the roles themselves are created by a migration
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// The first admin (secret: user secrets / App Service settings). Checked at startup: half a configuration stops the app
builder.Services.AddOptions<SeedOptions>()
    .Bind(builder.Configuration.GetSection(SeedOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddScoped<IdentitySeeder>();

// Content settings (footer links), checked at startup
builder.Services.AddOptions<SiteOptions>()
    .Bind(builder.Configuration.GetSection(SiteOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.ConfigureApplicationCookie(options =>
{
    // The login cookie is only ever sent over HTTPS (HttpOnly and SameSite=Lax are already the defaults)
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});
builder.Services.AddControllersWithViews(options =>
        // Every POST/PUT/DELETE to an MVC controller must carry the antiforgery token (X3); GET is never checked
        options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()))
    // Long text pages are localized views: for Swedish, Index.sv.cshtml is used when it exists, else Index.cshtml (§16 #52)
    .AddViewLocalization()
    // Validation messages: an attribute's ErrorMessage is a key in SharedResource*.resx, translated on the server
    // and in the client-side validation data
    .AddDataAnnotationsLocalization(options =>
        options.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(SharedResource)));

// A fixed, app-specific name instead of ".AspNetCore.Antiforgery.<code>": the code only keeps several apps on one
// host apart (on localhost cookies ignore the port), and a fixed name can be listed exactly on the privacy page.
// The protection itself is unchanged.
builder.Services.AddAntiforgery(options => options.Cookie.Name = "Orbit.Antiforgery");

// UI language (M11): texts from Resources/SharedResource*.resx
builder.Services.AddLocalization(options => options.ResourcesPath = SharedResource.ResourcesPath);
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    string[] cultures = [.. AppCultures.Supported];
    options.SetDefaultCulture(AppCultures.Default)
        .AddSupportedCultures(cultures)
        .AddSupportedUICultures(cultures);

    // Only the culture cookie (flag button) or, on a first visit, the browser's language decide; no ?culture= in URLs
    var queryStringProvider = options.RequestCultureProviders.OfType<QueryStringRequestCultureProvider>().Single();
    options.RequestCultureProviders.Remove(queryStringProvider);
});

// App day settings, checked at startup so a typo in the time zone stops the app instead of failing later
builder.Services.AddOptions<TimeOptions>()
    .Bind(builder.Configuration.GetSection(TimeOptions.SectionName))
    .ValidateDataAnnotations()
    .Validate(time => TimeZoneInfo.TryFindSystemTimeZoneById(time.TimeZoneId, out _),
        $"{TimeOptions.SectionName}:{nameof(TimeOptions.TimeZoneId)} is not a known time zone.")
    .ValidateOnStart();

// The only source of "now": tests replace TimeProvider with a fake one
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IClock, AppClock>();

// The only source of randomness (fuzz, R8): tests replace it with a fixed value
builder.Services.AddSingleton<IRandomSource, RandomSource>();

// Scheduler settings (checked at startup) and the scheduling rules built from them
builder.Services.AddScheduling(builder.Configuration);

// Application services: scoped, because they use the DbContext (one per request)
builder.Services.AddScoped<CardService>();
builder.Services.AddScoped<StudyService>();

var app = builder.Build();

// Creates the first admin, but only while the Seed settings are set; otherwise no database call at startup
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<IdentitySeeder>().SeedAdminAsync();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRequestLocalization();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
