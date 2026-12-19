using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json;
using Rotalia.Models;

namespace Rotalia.Services
{
    public class GooglePlacesService
    {
        private const string SearchTextUrl = "https://places.googleapis.com/v1/places:searchText";
        private const string PlaceDetailsBaseUrl = "https://places.googleapis.com/v1/places/";
        private const string FieldMask =
            "places.id,places.displayName,places.formattedAddress,places.primaryType,places.types," +
            "places.location,places.rating,places.regularOpeningHours,places.editorialSummary," +
            "places.photos,places.websiteUri,places.parkingOptions";

        // Aynı oturumda detay ve görsel isteğinin iki kez Place Details çağırmasını önleyen kısa süreli bellek önbelleği
        private static readonly ConcurrentDictionary<string, (GooglePhotoDto? Photo, DateTime FetchedAtUtc)> SessionPhotoCache =
            new(StringComparer.OrdinalIgnoreCase);
        private static readonly TimeSpan SessionPhotoCacheDuration = TimeSpan.FromMinutes(5);

        private static readonly HashSet<string> SupportedCities = new(StringComparer.OrdinalIgnoreCase)
        {
            "Ankara", "İzmir", "Bolu", "Eskişehir"
        };

        private static readonly HashSet<string> HistoricalTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "historical_landmark", "historical_place", "monument", "memorial",
            "mausoleum", "castle", "fortress", "archaeological_site", "ruins",
            "mosque", "church", "synagogue", "place_of_worship"
        };

        private static readonly HashSet<string> NaturalTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "national_park", "state_park", "nature_preserve", "park", "garden",
            "botanical_garden", "forest", "lake", "river", "waterfall", "beach",
            "mountain", "campground", "hiking_area", "wildlife_park", "scenic_spot"
        };

        private static readonly HashSet<string> CulturalTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "museum", "art_gallery", "cultural_center", "performing_arts_theater",
            "concert_hall", "opera_house", "theater", "library", "auditorium",
            "cultural_landmark", "convention_center", "art_studio"
        };

        private static readonly Dictionary<string, string> TurkishTypeLabels = new(StringComparer.OrdinalIgnoreCase)
        {
            ["historical_landmark"] = "Tarihi Yapı",
            ["historical_place"] = "Tarihi Mekân",
            ["monument"] = "Anıt",
            ["memorial"] = "Anıt Mezar / Anıt",
            ["mausoleum"] = "Anıt Mezar",
            ["castle"] = "Kale",
            ["fortress"] = "Kale / Hisar",
            ["archaeological_site"] = "Arkeolojik Alan",
            ["ruins"] = "Ören Yeri",
            ["mosque"] = "Cami",
            ["church"] = "Kilise",
            ["synagogue"] = "Sinagog",
            ["place_of_worship"] = "İbadethane",
            ["museum"] = "Müze",
            ["art_gallery"] = "Sanat Galerisi",
            ["cultural_center"] = "Kültür Merkezi",
            ["performing_arts_theater"] = "Tiyatro ve Sahne Sanatları",
            ["concert_hall"] = "Konser Salonu",
            ["opera_house"] = "Opera Binası",
            ["theater"] = "Tiyatro",
            ["library"] = "Kütüphane",
            ["auditorium"] = "Gösteri Salonu",
            ["cultural_landmark"] = "Kültürel Miras",
            ["convention_center"] = "Kongre ve Kültür Merkezi",
            ["art_studio"] = "Sanat Atölyesi",
            ["national_park"] = "Milli Park",
            ["state_park"] = "Tabiat Parkı",
            ["nature_preserve"] = "Doğa Koruma Alanı",
            ["park"] = "Şehir Parkı",
            ["garden"] = "Bahçe",
            ["botanical_garden"] = "Botanik Bahçesi",
            ["forest"] = "Orman Alanı",
            ["lake"] = "Göl",
            ["river"] = "Akarsu / Nehir",
            ["waterfall"] = "Şelale",
            ["beach"] = "Plaj / Sahil",
            ["mountain"] = "Dağ / Doğa Alanı",
            ["campground"] = "Kamp Alanı",
            ["hiking_area"] = "Doğa Yürüyüş Alanı",
            ["wildlife_park"] = "Doğal Yaşam Parkı",
            ["scenic_spot"] = "Seyir Noktası",
            ["tourist_attraction"] = "Turistik Mekân"
        };

        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public GooglePlacesService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        public async Task<List<GooglePlaceResult>> GetPlacesForCitiesAsync(List<City> cities, int maxPerCategory = 3)
        {
            List<GooglePlaceResult> allResults = new();
            HashSet<string> seenPlaceIds = new(StringComparer.OrdinalIgnoreCase);

            foreach (City city in cities)
            {
                if (!SupportedCities.Contains(city.CName))
                {
                    continue;
                }

                List<GooglePlaceResult> cityPlaces = await GetPlacesByCityAsync(city, maxPerCategory);

                foreach (GooglePlaceResult item in cityPlaces)
                {
                    if (seenPlaceIds.Add(item.GooglePlaceId))
                    {
                        allResults.Add(item);
                    }
                }
            }

            return allResults;
        }

        public async Task<List<GooglePlaceResult>> GetPlacesByCityAsync(City city, int maxPerCategory = 3)
        {
            List<GooglePlaceResult> results = new();
            // Aynı şehirde farklı sorgulardan gelen aynı GooglePlaceId kayıtlarını engeller
            HashSet<string> seenPlaceIds = new(StringComparer.OrdinalIgnoreCase);

            var queries = new List<(string Category, string TextQuery)>
            {
                ("Historical", $"{city.CName} tarihi yerler"),
                ("Historical", $"{city.CName} anıtlar"),
                ("Historical", $"{city.CName} kaleler"),
                ("Cultural", $"{city.CName} müze ve kültür merkezleri"),
                ("Cultural", $"{city.CName} sanat galerileri"),
                ("Natural", $"{city.CName} doğal parklar"),
                ("Natural", $"{city.CName} tabiat alanları")
            };

            foreach (var query in queries)
            {
                List<GooglePlaceDto> dtos = await SearchTextAsync(query.TextQuery, maxPerCategory);

                foreach (GooglePlaceDto dto in dtos)
                {
                    if (string.IsNullOrWhiteSpace(dto.Id) ||
                        string.IsNullOrWhiteSpace(dto.DisplayName?.Text) ||
                        dto.Location == null ||
                        !seenPlaceIds.Add(dto.Id))
                    {
                        continue;
                    }

                    string resolvedCategory = ResolveCategory(dto, query.Category);
                    results.Add(MapToResult(dto, city, resolvedCategory));
                }
            }

            return results;
        }

        private async Task<List<GooglePlaceDto>> SearchTextAsync(string textQuery, int maxResultCount)
        {
            string apiKey = GetApiKey();

            var body = new GoogleTextSearchRequest
            {
                TextQuery = textQuery,
                LanguageCode = "tr",
                RegionCode = "TR",
                PageSize = maxResultCount
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, SearchTextUrl);
            request.Headers.Add("X-Goog-Api-Key", apiKey);
            request.Headers.Add("X-Goog-FieldMask", FieldMask);
            request.Content = JsonContent.Create(body);

            using HttpResponseMessage response = await _httpClient.SendAsync(request);
            string json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Google Places API hatası ({(int)response.StatusCode}): {json}");
            }

            GoogleTextSearchResponse? parsed = JsonSerializer.Deserialize<GoogleTextSearchResponse>(json);
            return parsed?.Places ?? new List<GooglePlaceDto>();
        }

        private GooglePlaceResult MapToResult(GooglePlaceDto dto, City city, string category)
        {
            List<string> photoRefs = dto.Photos
                .Where(p => !string.IsNullOrWhiteSpace(p.Name))
                .Take(2)
                .Select(p => p.Name)
                .ToList();

            string workingHours = dto.RegularOpeningHours?.WeekdayDescriptions != null &&
                                  dto.RegularOpeningHours.WeekdayDescriptions.Count > 0
                ? string.Join(" | ", dto.RegularOpeningHours.WeekdayDescriptions)
                : string.Empty;

            bool? parkingStatus = dto.ParkingOptions?.GetParkingStatus();

            Place place = CreatePlaceByCategory(dto, category, parkingStatus);
            place.PName = dto.DisplayName!.Text;
            place.Address = dto.FormattedAddress ?? string.Empty;
            place.Description = dto.EditorialSummary?.Text ?? string.Empty;
            // API anahtarı sızıntısını ve kalıcı fotoğraf URL saklamasını önlemek için ImageURL boş bırakılır
            place.ImageURL = string.Empty;
            place.WorkingHours = workingHours;
            place.Rating = dto.Rating;
            place.PCenterLat = dto.Location!.Latitude;
            place.PCenterLng = dto.Location!.Longitude;
            place.CityID = city.CityID;

            return new GooglePlaceResult
            {
                GooglePlaceId = dto.Id,
                Category = category,
                Place = place,
                PhotoReferences = photoRefs,
                ParkingAvailable = parkingStatus
            };
        }

        // Google primaryType ve types etiketlerine göre mekânı Historical, Cultural veya Natural kategorisine atar
        public static string ResolveCategory(GooglePlaceDto dto, string fallbackCategory)
        {
            // 1. Öncelik: Anıtlar (ör. Anıtkabir), kaleler ve tarihi yapılar Historical olarak sınıflandırılır
            if (HasAnyType(dto, HistoricalTypes))
            {
                return "Historical";
            }

            // 2. Öncelik: primaryType üzerinden Natural / Cultural kontrolü
            if (!string.IsNullOrWhiteSpace(dto.PrimaryType))
            {
                if (NaturalTypes.Contains(dto.PrimaryType))
                {
                    return "Natural";
                }

                if (CulturalTypes.Contains(dto.PrimaryType))
                {
                    return "Cultural";
                }
            }

            // 3. Öncelik: types listesi üzerinden Natural / Cultural kontrolü
            if (HasAnyType(dto, NaturalTypes))
            {
                return "Natural";
            }

            if (HasAnyType(dto, CulturalTypes))
            {
                return "Cultural";
            }

            // Etiketlerden belirlenemezse arama sorgusunun kategorisi korunur
            return fallbackCategory;
        }

        // Google'ın ham İngilizce kategori etiketini okunabilir Türkçe açıklamaya çevirir
        public static string TranslateTypeToTurkish(string? googleType, string fallbackText)
        {
            if (!string.IsNullOrWhiteSpace(googleType) &&
                TurkishTypeLabels.TryGetValue(googleType.Trim(), out string? label))
            {
                return label;
            }

            return fallbackText;
        }

        private static bool HasAnyType(GooglePlaceDto dto, HashSet<string> targetTypes)
        {
            if (!string.IsNullOrWhiteSpace(dto.PrimaryType) && targetTypes.Contains(dto.PrimaryType))
            {
                return true;
            }

            return dto.Types.Any(t => !string.IsNullOrWhiteSpace(t) && targetTypes.Contains(t));
        }

        private static Place CreatePlaceByCategory(GooglePlaceDto dto, string category, bool? parkingStatus)
        {
            if (category == "Historical")
            {
                return new Historical
                {
                    HistoricalPeriod = string.Empty
                };
            }

            if (category == "Cultural")
            {
                return new Cultural
                {
                    EventCategory = TranslateTypeToTurkish(dto.PrimaryType, "Kültürel Mekân"),
                    WebsiteURL = dto.WebsiteUri ?? string.Empty
                };
            }

            return new Natural
            {
                ActivityType = TranslateTypeToTurkish(dto.PrimaryType, "Doğal Alan"),
                HasParking = parkingStatus == true
            };
        }

        // Yalnızca detayı açılan mekânın fotoğraf atıf bilgilerini (authorAttributions) sunucu üzerinden getirir
        public async Task<List<GoogleAuthorAttribution>> GetPhotoAttributionsAsync(string googlePlaceId)
        {
            if (string.IsNullOrWhiteSpace(googlePlaceId))
            {
                return new List<GoogleAuthorAttribution>();
            }

            GooglePhotoDto? firstPhoto = await GetFirstPhotoMetadataAsync(googlePlaceId);
            if (firstPhoto == null || firstPhoto.AuthorAttributions.Count == 0)
            {
                return new List<GoogleAuthorAttribution>();
            }

            return firstPhoto.AuthorAttributions
                .Where(a => !string.IsNullOrWhiteSpace(a.DisplayName))
                .ToList();
        }

        // Fotoğraf baytlarını API anahtarını yalnızca HTTP header'da göndererek sunucu tarafında çeker
        public async Task<GooglePlacePhotoResponse?> GetPlacePhotoAsync(string googlePlaceId, int maxWidthPx = 800)
        {
            if (string.IsNullOrWhiteSpace(googlePlaceId))
            {
                return null;
            }

            GooglePhotoDto? firstPhoto = await GetFirstPhotoMetadataAsync(googlePlaceId);
            if (firstPhoto == null || string.IsNullOrWhiteSpace(firstPhoto.Name))
            {
                return null;
            }

            int clampedWidth = Math.Clamp(maxWidthPx, 100, 1200);
            string mediaUrl = $"https://places.googleapis.com/v1/{firstPhoto.Name}/media?maxWidthPx={clampedWidth}";

            using var request = new HttpRequestMessage(HttpMethod.Get, mediaUrl);
            request.Headers.Add("X-Goog-Api-Key", GetApiKey());

            using HttpResponseMessage response = await _httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            byte[] bytes = await response.Content.ReadAsByteArrayAsync();
            if (bytes.Length == 0)
            {
                return null;
            }

            string contentType = response.Content.Headers.ContentType?.MediaType ?? "image/jpeg";
            return new GooglePlacePhotoResponse
            {
                Bytes = bytes,
                ContentType = contentType
            };
        }

        // Google Places Details (yalnızca photos alanı) üzerinden güncel fotoğraf referansını ve atıfını alır
        private async Task<GooglePhotoDto?> GetFirstPhotoMetadataAsync(string googlePlaceId)
        {
            if (SessionPhotoCache.TryGetValue(googlePlaceId, out var cached) &&
                DateTime.UtcNow - cached.FetchedAtUtc < SessionPhotoCacheDuration)
            {
                return cached.Photo;
            }

            string detailsUrl = $"{PlaceDetailsBaseUrl}{Uri.EscapeDataString(googlePlaceId)}";
            using var request = new HttpRequestMessage(HttpMethod.Get, detailsUrl);
            request.Headers.Add("X-Goog-Api-Key", GetApiKey());
            request.Headers.Add("X-Goog-FieldMask", "photos");

            using HttpResponseMessage response = await _httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            string json = await response.Content.ReadAsStringAsync();
            GooglePlaceDto? placeDto = JsonSerializer.Deserialize<GooglePlaceDto>(json);
            GooglePhotoDto? firstPhoto = placeDto?.Photos
                .FirstOrDefault(p => !string.IsNullOrWhiteSpace(p.Name));

            SessionPhotoCache[googlePlaceId] = (firstPhoto, DateTime.UtcNow);
            return firstPhoto;
        }

        private string GetApiKey()
        {
            string? apiKey = _configuration["GooglePlaces:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException("GooglePlaces:ApiKey yapılandırmada bulunamadı.");
            }

            return apiKey.Trim();
        }
    }
}

