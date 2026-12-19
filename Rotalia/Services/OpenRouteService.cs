
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Rotalia.Models;

namespace Rotalia.Services
{
    public class OpenRouteService
    {
        private const string MatrixUrl =
            "https://api.heigit.org/openrouteservice/v2/matrix/driving-car";

        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private readonly ILogger<OpenRouteService> _logger;

        public OpenRouteService(
            HttpClient httpClient,
            IOptions<ApiAyar> apiAyar,
            ILogger<OpenRouteService> logger)
        {
            _httpClient = httpClient;
            _apiKey = apiAyar.Value.OpenRouteServiceKey ?? string.Empty;
            _logger = logger;
        }

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(_apiKey);

        public async Task<int[,]> GetDurationMatrixAsync(
            List<Place> places)
        {
            int count = places.Count;
            int[,] matrix = new int[count, count];

            if (count < 2)
                return matrix;

            if (!IsConfigured)
            {
                _logger.LogWarning(
                    "OpenRouteService API anahtarı yapılandırılmamış.");
                return matrix;
            }

            try
            {
                var requestBody = new
                {
                    locations = places.Select(p => new[]
                    {
                        p.PCenterLng,
                        p.PCenterLat
                    }).ToArray(),

                    metrics = new[] { "duration" }
                };

                using var request =
                    new HttpRequestMessage(HttpMethod.Post, MatrixUrl);

                request.Headers.TryAddWithoutValidation(
                    "Authorization", _apiKey);

                request.Content = JsonContent.Create(requestBody);

                using HttpResponseMessage response =
                    await _httpClient.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "OpenRouteService başarısız oldu. HTTP: {StatusCode}",
                        (int)response.StatusCode);

                    return matrix;
                }

                string json =
                    await response.Content.ReadAsStringAsync();

                using JsonDocument doc =
                    JsonDocument.Parse(json);

                JsonElement root = doc.RootElement;

                if (!root.TryGetProperty(
                    "durations", out JsonElement durations) ||
                    durations.ValueKind != JsonValueKind.Array ||
                    durations.GetArrayLength() != count)
                {
                    _logger.LogWarning(
                        "OpenRouteService geçersiz süre matrisi döndürdü.");

                    return matrix;
                }

                for (int i = 0; i < count; i++)
                {
                    JsonElement row = durations[i];

                    if (row.ValueKind != JsonValueKind.Array ||
                        row.GetArrayLength() != count)
                    {
                        _logger.LogWarning(
                            "OpenRouteService matris satırının boyutu hatalı.");

                        return new int[count, count];
                    }

                    for (int j = 0; j < count; j++)
                    {
                        JsonElement value = row[j];

                        // Null veya geçersiz süreler 0 kalır.
                        // RouteCalculator bunlar için tahmin üretecek.
                        if (value.ValueKind != JsonValueKind.Number)
                            continue;

                        double seconds = value.GetDouble();

                        if (double.IsFinite(seconds) && seconds > 0)
                        {
                            matrix[i, j] =
                                (int)Math.Ceiling(seconds / 60.0);
                        }
                    }
                }

                return matrix;
            }
            catch (Exception ex) when (
                ex is HttpRequestException ||
                ex is JsonException ||
                ex is OperationCanceledException)
            {
                _logger.LogWarning(
                    ex,
                    "OpenRouteService isteği tamamlanamadı.");

                return new int[count, count];
            }
        }
    }
}
