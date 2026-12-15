using Rotalia.Models;

namespace Rotalia.Data
{
    // Projedeki 4 temel şehri veritabanına başlangıç verisi olarak ekleyen yardımcı sınıf
    public static class CitySeeder
    {
        // Şehirler veritabanında yoksa ekler; aynı şehrin tekrar eklenmesini engeller
        public static void SeedCities(AppDbContext db)
        {
            List<City> initialCities = new()
            {
                new City { CName = "Ankara", CenterLat = 39.9334, CenterLng = 32.8597 },
                new City { CName = "İzmir", CenterLat = 38.4237, CenterLng = 27.1428 },
                new City { CName = "Bolu", CenterLat = 40.7350, CenterLng = 31.6061 },
                new City { CName = "Eskişehir", CenterLat = 39.7767, CenterLng = 30.5206 }
            };

            bool anyAdded = false;

            foreach (City city in initialCities)
            {
                // Aynı isimde şehir zaten kayıtlıysa tekrar ekleme
                bool exists = db.Cities.Any(c => c.CName == city.CName);
                if (!exists)
                {
                    db.Cities.Add(city);
                    anyAdded = true;
                }
            }

            if (anyAdded)
            {
                db.SaveChanges();
            }
        }
    }
}

