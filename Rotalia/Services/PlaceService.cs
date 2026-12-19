using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Rotalia.Data;
using Rotalia.Models;

namespace Rotalia.Services
{
    public class PlaceService
    {
        // Aynı şehrin eşzamanlı olarak birden fazla kez yüklenmesini engelleyen şehir bazlı kilit
        private static readonly ConcurrentDictionary<int, SemaphoreSlim> CityLocks = new();

        private readonly OpenRouteService _openRouteService;
        private readonly AppDbContext _dbContext;
        private readonly GooglePlacesService _googlePlacesService;

        public PlaceService(AppDbContext dbContext,GooglePlacesService googlePlacesService,OpenRouteService openRouteService)
        {
            _dbContext = dbContext;
            _googlePlacesService = googlePlacesService;
            _openRouteService = openRouteService;
        }


        public async Task EnsureCityLoadedAsync(int cityId)// Şehir daha önce yüklenmediyse API'den çeker ve veritabanına kaydeder
        {
            SemaphoreSlim cityLock = CityLocks.GetOrAdd(cityId, _ => new SemaphoreSlim(1, 1));
            await cityLock.WaitAsync();

            try
            {
                City? city = await _dbContext.Cities.FindAsync(cityId);
                if (city != null)
                {
                    await _dbContext.Entry(city).ReloadAsync();
                }

                if (city == null || city.PlacesLoaded != null)//şehir zaten yüklenmişse çıkar
                {
                    return;
                }

                List<GooglePlaceResult> fetchedResults = await _googlePlacesService.GetPlacesByCityAsync(city);//apiden mekanları çeker

                // Veritabanında zaten var olan Google ID'lerini düz bir liste olarak alıyor
                List<string?> existingIds = await _dbContext.Places
                    .Select(p => p.GooglePlaceId)
                    .ToListAsync();

                foreach (GooglePlaceResult item in fetchedResults)
                {
                    if (string.IsNullOrWhiteSpace(item.GooglePlaceId))
                    {
                        continue;
                    }

                    // Bu mekan zaten veritabanında varsa tekrar ekleme existing
                    if (existingIds.Contains(item.GooglePlaceId))
                    {
                        continue;
                    }

                    Place place = item.Place;
                    place.GooglePlaceId = item.GooglePlaceId;
                    place.CityID = city.CityID;

                    _dbContext.Places.Add(place);
                    existingIds.Add(item.GooglePlaceId);
                }

                // İşlem bitti, şehri "yüklendi" olarak işaretle ve kaydet
                city.PlacesLoaded = DateTime.UtcNow;
                await _dbContext.SaveChangesAsync();
                await EnsureTravelDurationsLoadedAsync(cityId);
            }
            finally
            {
                cityLock.Release();
            }
        }

        // Tüm mekanları veritabanından getirir
        public async Task<List<GooglePlaceResult>> GetAllPlacesAsync()
        {
            List<Place> places = await _dbContext.Places.AsNoTracking().ToListAsync();
            return places.Select(MapToResult).ToList();
        }

        // Mevcut filtreleme mantığını koruyarak doğrudan veritabanı üzerinden sorgular
        public async Task<List<GooglePlaceResult>> GetFilteredPlacesAsync(PlaceFilter? filter)
        {
            IQueryable<Place> query = _dbContext.Places.AsNoTracking();

            if (filter != null)
            {
                if (filter.CityID.HasValue)
                {
                    query = query.Where(p => p.CityID == filter.CityID.Value);
                }

                if (!string.IsNullOrWhiteSpace(filter.Category))
                {
                    string selectedCategory = filter.Category.Trim();

                    if (selectedCategory.Equals("Historical", StringComparison.OrdinalIgnoreCase))
                    {
                        query = query.Where(p => p is Historical);
                    }
                    else if (selectedCategory.Equals("Cultural", StringComparison.OrdinalIgnoreCase))
                    {
                        query = query.Where(p => p is Cultural);
                    }
                    else if (selectedCategory.Equals("Natural", StringComparison.OrdinalIgnoreCase))
                    {
                        query = query.Where(p => p is Natural);
                    }
                }

                if (filter.MinRating.HasValue)
                {
                    query = query.Where(p => p.Rating.HasValue && p.Rating.Value >= filter.MinRating.Value);
                }
            }

            List<Place> filteredPlaces = await query.ToListAsync();
            return filteredPlaces.Select(MapToResult).ToList();
        }

        public async Task<GooglePlaceResult?> GetPlaceByGoogleIdAsync(string googlePlaceId)
        {
            Place? place = await _dbContext.Places
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.GooglePlaceId != null &&
                                          p.GooglePlaceId.ToLower() == googlePlaceId.ToLower());

            return place == null ? null : MapToResult(place);
        }

        private static GooglePlaceResult MapToResult(Place place)//place nesnesini Googleplaece nesnesine dönüştürür
        {
            string category = string.Empty;

            if (place is Historical)
            {
                category = "Historical";
            }
            else if (place is Cultural)
            {
            category = "Cultural";
            }
            else if (place is Natural)
            {
                category = "Natural";
            }

            return new GooglePlaceResult
            {
            GooglePlaceId = place.GooglePlaceId ?? string.Empty,
            Category = category,
            Place = place
        };
    }
        private async Task EnsureTravelDurationsLoadedAsync(int cityId)//tüm süreleri veritabanına kaydeder
        {
            List<Place> cityPlaces = await _dbContext.Places
                .AsNoTracking()
                .Where(p => p.CityID == cityId)
                .OrderBy(p => p.PlaceID)
                .ToListAsync();

            if (cityPlaces.Count < 2)
            {
                return;
            }

            int[,] matrix = await _openRouteService.GetDurationMatrixAsync(cityPlaces);

            List<TravelDuration> rows = new();
            int count = cityPlaces.Count;

            for (int i = 0; i < count; i++)
            {
                for (int j = 0; j < count; j++)
                {
                    if (i == j)
                    {
                        continue;
                    }

                    rows.Add(new TravelDuration
                    {
                        CityId = cityId,
                        FromPlaceId = cityPlaces[i].PlaceID,
                        ToPlaceId = cityPlaces[j].PlaceID,
                        TravelTime = matrix[i, j]
                    });
                }
            }

            _dbContext.TravelDurations.AddRange(rows);
            await _dbContext.SaveChangesAsync();
        }
    }
}