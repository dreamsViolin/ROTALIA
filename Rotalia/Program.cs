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

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();