namespace Rotalia.Models
{
    public class TravelDuration
    {

        public int Id { get; set; }

        public int CityId { get; set; }

        public int FromPlaceId { get; set; }
        public int ToPlaceId { get; set; }

        public int TravelTime { get; set; }// süre dakika cinsinden








    }
}
