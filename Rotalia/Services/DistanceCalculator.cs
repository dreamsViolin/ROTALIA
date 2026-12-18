using Microsoft.AspNetCore.Connections.Features;


/*route calculatorda starting pointden sonraki ilk durağı belirlemek için kullanıldı
 * amacı iki gps noktası arasındaki mesafeyi kuş uçuşu hesaplamak
 * normalde filtreleme işleminde şehir merkezinden uzaklık ile eleme yapmak için kullanılaacak
 * hesaplama metre cinsinden yapıldı
 * haversine kullanmama sebebim şehirde mesafenin küresellikten etkilenmeyecek
 * büyüklükte olması
 *
 */


namespace Rotalia.Services
{
    public class DistanceCalculator
    {
        private const  double EarthR = 6371; // DÜNYA yarıçap km

        public static double CalculateDistanceM(double lat1, double lon1, double lat2, double lon2)//metre cinsinden
        {
            double lat1Rad = DegreesToRadians(lat1);
            
            double lon1Rad = DegreesToRadians(lon1);
            
            double lat2Rad = DegreesToRadians(lat2);
            
            double lon2Rad = DegreesToRadians(lon2);

            double deltaLat = lat2Rad - lat1Rad;
            double deltaLon = lon2Rad - lon1Rad;

            double avgLat = (lat1Rad + lat2Rad) / 2.0;//cos

            double x = deltaLon * Math.Cos(avgLat);
            
            double y = deltaLat;
            return Math.Sqrt(x * x + y * y) * EarthR * 1000; // Metre cinsinden
        }

        private static double DegreesToRadians(double degrees)
        {
            return degrees * (Math.PI / 180);
        }
    }
}
