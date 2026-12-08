namespace Rotalia.Models
{
    public class Natural : Place
    {
        public string ActivityType { get; set; } = string.Empty;

        public override string GetCategorySummary() => $"Activity Type: {ActivityType}, Free Entry: {(isFree ? "Ücretsiz" : "Ücretli")}";
    }
}
