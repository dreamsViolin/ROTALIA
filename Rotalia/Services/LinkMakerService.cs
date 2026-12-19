using System.Globalization;
using Rotalia.Models;

namespace Rotalia.Services
{
    public class LinkMakerService
    {
        public string BuildLink(
            List<Place> orderedRoute,
            double? startingLat = null,
            double? startingLng = null)
        {
            if (orderedRoute is null || orderedRoute.Count == 0)
            {
                return string.Empty;
            }

            static string FormatConverter(double lat, double lng) =>//google koordinatlarına çevirir ai-f
                $"{lat.ToString(CultureInfo.InvariantCulture)},{lng.ToString(CultureInfo.InvariantCulture)}";

            bool hasStartingPoint = startingLat.HasValue && startingLng.HasValue;

            string origin = hasStartingPoint
                ? FormatConverter(startingLat!.Value, startingLng!.Value)
                : FormatConverter(orderedRoute[0].PCenterLat, orderedRoute[0].PCenterLng);

            Place lastStop = orderedRoute[^1];
            string destination = FormatConverter(lastStop.PCenterLat, lastStop.PCenterLng);

            
            int startIndex = hasStartingPoint ? 0 : 1;//başlangıç girildi mi
            var waypointStops = orderedRoute
                .Skip(startIndex)//girilmediyse atla
                .Take(Math.Max(0, orderedRoute.Count - startIndex - 1))
                .Select(p => FormatConverter(p.PCenterLat, p.PCenterLng));

            string waypoints = string.Join("|", waypointStops);

            string url =
                $"https://www.google.com/maps/dir/?api=1&origin={origin}&destination={destination}&travelmode=driving";

            if (!string.IsNullOrEmpty(waypoints))
            {
                url += $"&waypoints={Uri.EscapeDataString(waypoints)}";
            }

            return url;
        }
    }
}