namespace Rotalia.Models
{
    public abstract class Place 
    {
        public int PID { get; set; }
        
        public string PName { get; set; } = string.Empty;

        public string Address {  get; set; } = string.Empty;

        public string Description {  get; set; } = string.Empty;

        public string ImageURL {  get; set; } = string.Empty;

        public bool isFree { get; set; }

        public double PCenterLat { get; set; }
        public double PCenterLng { get; set; }

        public int CityID { get; set; }

        public abstract string GetCategorySummary();

    }
}
