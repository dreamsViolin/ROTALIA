using Microsoft.EntityFrameworkCore;
using Rotalia.Data;
using Rotalia.Models;

namespace Rotalia.Services
{
    public class RouteCalculator
    {
        private readonly AppDbContext _dbContext;

        public RouteCalculator(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<Place>> CalculateRouteAsync(
            int cityId,
            double startLat,
            double startLng,
            List<Place> selectedPlaces)
        {
            if (selectedPlaces == null || selectedPlaces.Count <= 1)
            {
                return selectedPlaces ?? new List<Place>();
            }

            List<TravelDuration> durations = await _dbContext.TravelDurations//süre matrisini çeker
                .AsNoTracking()
                .Where(t => t.CityId == cityId)
                .ToListAsync();

            // PlaceID'yi matris indeksine (0, 1, 2...) çevirmek için sözlük
            int count = selectedPlaces.Count;
            Dictionary<int, int> placeIdToIndex = new();
            for (int i = 0; i < count; i++)
            {
                placeIdToIndex[selectedPlaces[i].PlaceID] = i;
            }

            // 2 boyutlu süre matrisini (int[,]) doldur
            int[,] matrix = new int[count, count];
            for (int i = 0; i < durations.Count; i++)
            {
                TravelDuration item = durations[i];
                if (placeIdToIndex.ContainsKey(item.FromPlaceId) &&
                    placeIdToIndex.ContainsKey(item.ToPlaceId))
                {
                    int fromIdx = placeIdToIndex[item.FromPlaceId];
                    int toIdx = placeIdToIndex[item.ToPlaceId];
                    matrix[fromIdx, toIdx] = item.TravelTime;
                }
            }

            // 2. Başlangıç noktasından seçilen tüm duraklara DistanceCalculator ile kuş uçuşu mesafe hesapla
            int firstIndex = 0;
            double minDistance = double.MaxValue;

            for (int i = 0; i < count; i++)
            {
                double distance = DistanceCalculator.CalculateDistanceM(
                    startLat,
                    startLng,
                    selectedPlaces[i].PCenterLat,
                    selectedPlaces[i].PCenterLng);

                if (distance < minDistance)
                {
                    minDistance = distance;
                    firstIndex = i;
                }
            }

            // 3. Ziyaret edilmeyen duraklar arasında matristeki en kısa süreyi for döngüsüyle bularak sırala
            bool[] visited = new bool[count];
            List<Place> orderedRoute = new();

            int currentIndex = firstIndex;
            visited[currentIndex] = true;
            orderedRoute.Add(selectedPlaces[currentIndex]);

            for (int step = 1; step < count; step++)
            {
                int nextIndex = -1;
                int shortestTime = int.MaxValue;

                for (int candidate = 0; candidate < count; candidate++)
                {
                    if (visited[candidate])
                    {
                        continue;
                    }

                    int travelTime = matrix[currentIndex, candidate];
                    if (travelTime < shortestTime)
                    {
                        shortestTime = travelTime;
                        nextIndex = candidate;
                    }
                }

                if (nextIndex == -1)
                {
                    break;
                }

                visited[nextIndex] = true;
                orderedRoute.Add(selectedPlaces[nextIndex]);
                currentIndex = nextIndex;
            }

            return orderedRoute;
        }
    }
}