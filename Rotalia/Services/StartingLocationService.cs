using System.Net.Http.Json;
using System.Text.Json;
using Rotalia.Models;

namespace Rotalia.Services
{
    public class StartingLocationService
    {
        private const string SearchTextUrl = "https://places.googleapis.com/v1/places:searchText";

        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public StartingLocationService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        public async Task<(double Lat, double Lng)?> GetCoordinatesAsync(string address)
        {
            if (string.IsNullOrWhiteSpace(address))//boşsa null
            {
                return null;
            }

            string? apiKey = _configuration["GooglePlaces:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException("GooglePlaces:ApiKey bulunamadı.");
            }

            var body = new GoogleTextSearchRequest
            {
                TextQuery = address,
                LanguageCode = "tr",
                RegionCode = "TR",
                PageSize = 1//standart google request yapısı
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, SearchTextUrl);
            request.Headers.Add("X-Goog-Api-Key", apiKey.Trim());
            request.Headers.Add("X-Goog-FieldMask", "places.location");
            request.Content = JsonContent.Create(body);

            using HttpResponseMessage response = await _httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            string json = await response.Content.ReadAsStringAsync();
            GoogleTextSearchResponse? parsed = JsonSerializer.Deserialize<GoogleTextSearchResponse>(json);
            GoogleLatLng? location = parsed?.Places?.FirstOrDefault()?.Location;

            if (location is null)
            {
                return null;
            }

            return (location.Latitude, location.Longitude);
        }
    }
}