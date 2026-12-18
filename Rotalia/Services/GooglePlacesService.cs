using System.Net.Http.Json;
using System.Text.Json;
using Rotalia.Models;

namespace Rotalia.Services
{
    public class GooglePlacesService
    {
        private const string SearchTextUrl = "https://places.googleapis.com/v1/places:searchText";
        private const string FieldMask =
            "places.id,places.displayName,places.formattedAddress,places.primaryType,places.types," +
            "places.location,places.rating,places.regularOpeningHours,places.editorialSummary," +
            "places.photos,places.websiteUri,places.parkingOptions";

        private static readonly HashSet<string> SupportedCities = new(StringComparer.OrdinalIgnoreCase)
        {
            "Ankara", "İzmir", "Bolu", "Eskişehir"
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
            HashSet<(string GooglePlaceId, string Category)> seenPlaces = new();

            foreach (City city in cities)
            {
                if (!SupportedCities.Contains(city.CName))
                {
                    continue;
                }

                List<GooglePlaceResult> cityPlaces = await GetPlacesByCityAsync(city, maxPerCategory);

                foreach (GooglePlaceResult item in cityPlaces)
                {
                    if (seenPlaces.Add((item.GooglePlaceId, item.Category)))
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
                HashSet<string> seenCategoryIds = new(StringComparer.OrdinalIgnoreCase);
                List<GooglePlaceDto> dtos = await SearchTextAsync(query.TextQuery, maxPerCategory);

                foreach (GooglePlaceDto dto in dtos)
                {
                    if (string.IsNullOrWhiteSpace(dto.Id) ||
                        string.IsNullOrWhiteSpace(dto.DisplayName?.Text) ||
                        dto.Location == null ||
                        !seenCategoryIds.Add(dto.Id))
                    {
                        continue;
                    }

                    results.Add(MapToResult(dto, city, query.Category));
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

            string? firstPhotoName = photoRefs.FirstOrDefault();
            place.ImageURL = string.IsNullOrWhiteSpace(firstPhotoName)
                ? string.Empty
                : $"https://places.googleapis.com/v1/{firstPhotoName}/media?maxWidthPx=800&key={GetApiKey()}";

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
                    EventCategory = dto.PrimaryType ?? string.Empty,
                    WebsiteURL = dto.WebsiteUri ?? string.Empty
                };
            }

            return new Natural
            {
                ActivityType = dto.PrimaryType ?? string.Empty,
                HasParking = parkingStatus == true
            };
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

