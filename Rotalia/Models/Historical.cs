namespace Rotalia.Models
{
    public class Historical : Place
    {
        public string HistoricalPeriod { get; set; } = string.Empty;

        public override string GetCategorySummary() => $"Historical Period: {HistoricalPeriod}, Free Entry: {(isFree ? "Ücretsiz" : "Ücretli")}";
    }
}
