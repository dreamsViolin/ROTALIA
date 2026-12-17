using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Rotalia.Models;

namespace Rotalia.Services
{
    public class OpenRouteService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;

        public OpenRouteService(HttpClient httpClient, IOptions<ApiAyar> apiAyar)
        {
            _httpClient = httpClient;
            _apiKey = apiAyar.Value.OpenRouteServiceKey ?? string.Empty;
        }

        // Verilen lokasyonlar arasındaki süre matrisini (dakika cinsinden) hesaplayıp 2 boyutlu dizi döndürür
        public async Task<int[,]> GetDurationMatrixAsync(List<Place> places)//matrix oluştur,async donmayı önler
        {
            int count = places.Count;
            int[,] matrix = new int[count, count];//iki boyutlu dizi oluşturur

            for (int i = 0; i < count; i++)
            {
                for (int j = 0; j < count; j++)
                {
                    if (i == j)
                    {
                        matrix[i, j] = 0;
                        continue;
                    }

                    int minutes = await GetTravelTimeMinutesAsync(places[i], places[j]);//indis değeri 
                    matrix[i, j] = minutes;
                }
            }

            return matrix;
        }

        
        private async Task<int> GetTravelTimeMinutesAsync(Place from, Place to)//dakika cinsinden seyahat süresi aipromax++++
        {
            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                return 0;
            }

            
            string start = $"{from.PCenterLng.ToString(CultureInfo.InvariantCulture)},{from.PCenterLat.ToString(CultureInfo.InvariantCulture)}";// OpenRouteService koordinatları boylam enlem veriyor 
            string end = $"{to.PCenterLng.ToString(CultureInfo.InvariantCulture)},{to.PCenterLat.ToString(CultureInfo.InvariantCulture)}";

            string url = $"https://api.openrouteservice.org/v2/directions/driving-car?api_key={_apiKey}&start={start}&end={end}";

            HttpResponseMessage response = await _httpClient.GetAsync(url);//??
            if (!response.IsSuccessStatusCode)
            {
                return 0;
            }

            string json = await response.Content.ReadAsStringAsync();

            using JsonDocument doc = JsonDocument.Parse(json);
            JsonElement root = doc.RootElement;//???????

            if (root.TryGetProperty("features", out JsonElement features) && features.GetArrayLength() > 0)
            {
                JsonElement summary = features[0].GetProperty("properties").GetProperty("summary");
                double durationSeconds = summary.GetProperty("duration").GetDouble();

                
                return (int)Math.Ceiling(durationSeconds / 60.0);//veri saniyeden dak,kaya döndü ,,,ceiling yukarı yuvarlıyor
            }//int bölmesi yapıp üste yuvarlamaktan daha performanslı

            return 0;
        }
    }
}