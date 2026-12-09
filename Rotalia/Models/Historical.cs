namespace Rotalia.Models
{
    public class Historical : Place
    {
        public string HistoricalPeriod { get; set; } = string.Empty;

        public override string GetCategorySummary() => $"Historical Period: {HistoricalPeriod}, Rate of like: {Rating}";
    }
}
