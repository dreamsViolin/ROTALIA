using Rotalia.Models;

namespace Rotalia.Services
{
    public class PlaceService
    {
        private List<GooglePlaceResult> _places = new();

        public void SetPlaces(List<GooglePlaceResult> places)
        {
            _places = places ?? new List<GooglePlaceResult>();
        }

        public List<GooglePlaceResult> GetAllPlaces()
        {
            return _places.ToList();
        }

        public List<GooglePlaceResult> GetFilteredPlaces(PlaceFilter? filter)
        {
            if (filter == null)
            {
                return _places.ToList();
            }

            IEnumerable<GooglePlaceResult> query = _places;

            if (filter.CityID.HasValue)
            {
                query = query.Where(item => item.Place.CityID == filter.CityID.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.Category))
            {
                string selectedCategory = filter.Category.Trim();

                if (selectedCategory.Equals("Historical", StringComparison.OrdinalIgnoreCase))
                {
                    query = query.Where(item => item.Place is Historical);
                }
                else if (selectedCategory.Equals("Cultural", StringComparison.OrdinalIgnoreCase))
                {
                    query = query.Where(item => item.Place is Cultural);
                }
                else if (selectedCategory.Equals("Natural", StringComparison.OrdinalIgnoreCase))
                {
                    query = query.Where(item => item.Place is Natural);
                }
            }

            if (filter.MinRating.HasValue)
            {
                query = query.Where(item =>
                    item.Place.Rating.HasValue &&
                    item.Place.Rating.Value >= filter.MinRating.Value);
            }

            return query.ToList();
        }

        public GooglePlaceResult? GetPlaceByGoogleId(string googlePlaceId)
        {
            return _places.FirstOrDefault(item =>
                item.GooglePlaceId.Equals(googlePlaceId, StringComparison.OrdinalIgnoreCase));
        }

        // API anahtarı hazır olana kadar arayüzü test etmek için yalnızca bellekte kullanılan geçici veriler
        public List<GooglePlaceResult> GetTemporaryTestPlaces(List<City> cities)
        {
            List<GooglePlaceResult> testPlaces = new();

            foreach (City city in cities)
            {
                if (city.CName.Equals("Ankara", StringComparison.OrdinalIgnoreCase))
                {
                    testPlaces.Add(CreateHistorical("test-ank-1", city.CityID, "Anadolu Medeniyetleri Müzesi",
                        "Gözcü Sk. No:2, Ulus, Altındağ/Ankara",
                        "Anadolu arkeolojisine ait zengin eserlerin sergilendiği tarihi müze.",
                        "Her gün 08:30 - 17:30", 4.8, 39.9381, 32.8619));

                    testPlaces.Add(CreateCultural("test-ank-2", city.CityID, "CSO Ada Ankara",
                        "Talatpaşa Blv. No:38, Altındağ/Ankara",
                        "Cumhurbaşkanlığı Senfoni Orkestrası konser ve kültür merkezi.",
                        "Etkinlik saatlerine göre açık", 4.7, 39.9362, 32.8511, "Konser Salonu"));

                    testPlaces.Add(CreateNatural("test-ank-3", city.CityID, "Kuğulu Park",
                        "Tunalı Hilmi Cd., Çankaya/Ankara",
                        "Ankara merkezde kuğuları ve yeşil alanıyla bilinen şehir parkı.",
                        "24 saat açık", 4.6, 39.9022, 32.8602, "Şehir Parkı", null));
                }
                else if (city.CName.Equals("İzmir", StringComparison.OrdinalIgnoreCase))
                {
                    testPlaces.Add(CreateHistorical("test-izm-1", city.CityID, "Konak Saat Kulesi",
                        "Konak Meydanı, Konak/İzmir",
                        "1901 yılında inşa edilmiş İzmir'in simge tarihi saat kulesi.",
                        "24 saat açık", 4.7, 38.4189, 27.1287));

                    testPlaces.Add(CreateCultural("test-izm-2", city.CityID, "İzmir Atatürk Müzesi",
                        "Atatürk Cd. No:248, Alsancak, Konak/İzmir",
                        "Atatürk'ün İzmir ziyaretlerinde kaldığı tarihi konak ve müze.",
                        "Salı - Pazar 08:30 - 17:30", 4.8, 38.4328, 27.1411, "Müze"));

                    testPlaces.Add(CreateNatural("test-izm-3", city.CityID, "Kültürpark",
                        "Mimar Sinan Mah., Konak/İzmir",
                        "Geniş yürüyüş yolları ve yeşil alanlara sahip şehir parkı.",
                        "06:00 - 23:00", 4.5, 38.4275, 27.1464, "Park", true));
                }
                else if (city.CName.Equals("Bolu", StringComparison.OrdinalIgnoreCase))
                {
                    testPlaces.Add(CreateHistorical("test-bol-1", city.CityID, "Yıldırım Bayezid Camii",
                        "Büyükcami Mah., Merkez/Bolu",
                        "14. yüzyılda inşa edilen tarihi Osmanlı camisi.",
                        "Her gün ziyarete açık", 4.6, 40.7327, 31.6083));

                    testPlaces.Add(CreateCultural("test-bol-2", city.CityID, "Bolu Müzesi",
                        "İzzet Baysal Cd., Merkez/Bolu",
                        "Bolu ve çevresine ait arkeolojik ve etnografik eserlerin sergilendiği müze.",
                        "Salı - Pazar 08:30 - 17:00", 4.4, 40.7354, 31.6075, "Müze"));

                    testPlaces.Add(CreateNatural("test-bol-3", city.CityID, "Gölcük Tabiat Parkı",
                        "Bolu Merkez, Gölcük Yolu",
                        "Çam ormanlarıyla çevrili göl manzaralı doğa ve yürüyüş alanı.",
                        "08:00 - 20:00", 4.8, 40.6544, 31.6264, "Tabiat Parkı", true));
                }
                else if (city.CName.Equals("Eskişehir", StringComparison.OrdinalIgnoreCase))
                {
                    testPlaces.Add(CreateHistorical("test-esk-1", city.CityID, "Kurşunlu Külliyesi",
                        "Paşa Mah., Odunpazarı/Eskişehir",
                        "16. yüzyıldan kalma cami, kervansaray ve sanat atölyelerini barındıran külliye.",
                        "Her gün 09:00 - 18:00", 4.7, 39.7642, 30.5256));

                    testPlaces.Add(CreateCultural("test-esk-2", city.CityID, "Odunpazarı Modern Müze",
                        "Şarkiye Mah., Atatürk Blv. No:37, Odunpazarı/Eskişehir",
                        "Çağdaş sanat sergilerine ev sahipliği yapan modern mimarili müze.",
                        "Salı - Pazar 10:00 - 18:00", 4.7, 39.7634, 30.5228, "Modern Sanat Müzesi"));

                    testPlaces.Add(CreateNatural("test-esk-3", city.CityID, "Sazova Bilim Kültür ve Sanat Parkı",
                        "Sazova Mah., Tepebaşı/Eskişehir",
                        "Göleti, yeşil alanları ve tematik yapılarıyla geniş şehir parkı.",
                        "08:00 - 22:00", 4.6, 39.7615, 30.4757, "Park", false));
                }
            }

            return testPlaces;
        }

        private static GooglePlaceResult CreateHistorical(
            string id, int cityId, string name, string address,
            string description, string hours, double rating, double lat, double lng)
        {
            return new GooglePlaceResult
            {
                GooglePlaceId = id,
                Category = "Historical",
                Place = new Historical
                {
                    PName = name,
                    Address = address,
                    Description = description,
                    WorkingHours = hours,
                    Rating = rating,
                    PCenterLat = lat,
                    PCenterLng = lng,
                    CityID = cityId
                }
            };
        }

        private static GooglePlaceResult CreateCultural(
            string id, int cityId, string name, string address,
            string description, string hours, double rating, double lat, double lng, string eventCategory)
        {
            return new GooglePlaceResult
            {
                GooglePlaceId = id,
                Category = "Cultural",
                Place = new Cultural
                {
                    PName = name,
                    Address = address,
                    Description = description,
                    WorkingHours = hours,
                    Rating = rating,
                    PCenterLat = lat,
                    PCenterLng = lng,
                    CityID = cityId,
                    EventCategory = eventCategory
                }
            };
        }

        private static GooglePlaceResult CreateNatural(
            string id, int cityId, string name, string address,
            string description, string hours, double rating, double lat, double lng,
            string activityType, bool? parkingAvailable)
        {
            return new GooglePlaceResult
            {
                GooglePlaceId = id,
                Category = "Natural",
                ParkingAvailable = parkingAvailable,
                Place = new Natural
                {
                    PName = name,
                    Address = address,
                    Description = description,
                    WorkingHours = hours,
                    Rating = rating,
                    PCenterLat = lat,
                    PCenterLng = lng,
                    CityID = cityId,
                    ActivityType = activityType,
                    HasParking = parkingAvailable == true
                }
            };
        }
    }
}

