namespace Rotalia.Models
{
    public class Historical : Place
    {
        public string HistoricalPeriod { get; set; } = string.Empty;

        public bool isFree { get; set; }
        public abstract string GetCategorySummary()
        {

        }
    }
}
