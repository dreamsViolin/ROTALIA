namespace Rotalia.Models
{
    public class City
    {
        public int CityID { get; set; }
        public string CName { get; set; } = string.Empty;
        public double CenterLat { get; set; }
        public double CenterLng { get; set; }

        public DateTime? PlacesLoaded { get; set; }//nullable olmalı değer atanmasın diye
        
        public List<Place> Places { get; set; } = new();
 
    }
}
