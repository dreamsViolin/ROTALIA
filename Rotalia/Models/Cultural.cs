namespace Rotalia.Models
{
    public class Cultural : Place
    {
        public string EventCategory { get; set; } = string.Empty;

        public string WebsiteURL { get; set; } = string.Empty;
        public override string GetCategorySummary() => $"Event Category: {EventCategory}, Website for tickets: {WebsiteURL}" +
            $" Rate of likes : {Rating}";
    }
}
