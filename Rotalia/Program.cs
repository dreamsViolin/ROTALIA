using System.Threading.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Rotalia.Components;
using Rotalia.Data;
using Rotalia.Models;
using Rotalia.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddScoped<LinkMakerService>();//rota linki oluşturma
builder.Services.AddHttpClient<StartingLocationService>();//başlangıç noktasının coğrafi konumu
builder.Services.AddScoped<RouteCalculator>();// rota süresi hesaplama
builder.Services.AddHttpClient<OpenRouteService>();//openrouteservice api bağlantısı
builder.Services.Configure<ApiAyar>(builder.Configuration.GetSection("ApiKeys"));//api bağlantısı


builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddDbContextFactory<AppDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped(p =>
    p.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext());

builder.Services.AddScoped<TripPlanningState>();//gezi planlama durumu
builder.Services.AddScoped<PlaceService>();//mekan servisi
builder.Services.AddHttpClient<GooglePlacesService>();//google places api bağlantısı

builder.Services.AddHttpClient<
    ITravelAssistantService,
    GeminiTravelAssistantService>();

// Yalnızca fotoğraf proxy endpoint'i için IP bazlı dakikada 20 istek sınırı
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("place-photo-limit", httpContext =>
    {
        string clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: clientIp,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
    });
});

var app = builder.Build();

// Uygulama başlarken 4 temel şehir veritabanında yoksa ekle
using (var scope = app.Services.CreateScope())
{
    var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>();
    using var db = dbFactory.CreateDbContext();
    CitySeeder.SeedCities(db);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();
app.UseRateLimiter();

app.MapStaticAssets();

// Fotoğrafları API anahtarını tarayıcıya, veritabanına veya loglara sızdırmadan sunucu üzerinden sunar
app.MapGet("/api/place-photo/{googlePlaceId}", async (
    string googlePlaceId,
    IDbContextFactory<AppDbContext> dbFactory,
    GooglePlacesService googlePlacesService,
    IWebHostEnvironment env) =>
{
    // Geçersiz format kontrolü (kötüye kullanımı engeller)
    if (string.IsNullOrWhiteSpace(googlePlaceId) ||
        googlePlaceId.Length > 128 ||
        !System.Text.RegularExpressions.Regex.IsMatch(googlePlaceId, "^[A-Za-z0-9_-]+$"))
    {
        return Results.BadRequest();
    }

    // Yalnızca veritabanımızda kayıtlı mekânlar için fotoğraf isteğine izin ver
    await using AppDbContext db = await dbFactory.CreateDbContextAsync();
    bool placeExists = await db.Places
        .AsNoTracking()
        .AnyAsync(p => p.GooglePlaceId == googlePlaceId);

    if (!placeExists)
    {
        return Results.NotFound();
    }

    try
    {
        GooglePlacePhotoResponse? photo = await googlePlacesService.GetPlacePhotoAsync(googlePlaceId);
        if (photo != null && photo.Bytes.Length > 0)
        {
            return Results.File(photo.Bytes, photo.ContentType);
        }
    }
    catch (Exception)
    {
        // Hata durumunda anahtar sızdırmadan varsayılan görsele düşülür
    }

    string defaultPhotoPath = Path.Combine(env.WebRootPath, "images", "default-place.jpg");
    if (File.Exists(defaultPhotoPath))
    {
        return Results.File(defaultPhotoPath, "image/jpeg");
    }

    return Results.NotFound();
}).RequireRateLimiting("place-photo-limit");

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();