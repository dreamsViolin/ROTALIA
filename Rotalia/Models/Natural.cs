namespace Rotalia.Models
{
    public class Natural : Place
    {
        public string ActivityType { get; set; } = string.Empty;

        public bool HasParking { get; set; }

        public override string GetCategorySummary() => $"Activity Type: {ActivityType}, Parking feature: {(HasParking ? "Var" : "Yok")}" +
            $" Rate of likes : {Rating}";
    }
}
