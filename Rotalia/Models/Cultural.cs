namespace Rotalia.Models
{
    public class Cultural : Place
    {
        public string EventCategory { get; set; } = string.Empty;
        public override string GetCategorySummary() => $"Event Category: {EventCategory}, Free Entry: {(isFree ? "Ücretsiz" : "Ücretli")}";
    }
}
