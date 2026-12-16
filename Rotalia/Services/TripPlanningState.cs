using Rotalia.Models;

namespace Rotalia.Services;

public class TripPlanningState
{
    public TripPlanningRequest Request { get; } = new();

    public List<GooglePlaceResult> SelectedPlaces { get; } = new();

    // Kullanıcının gezi için belirlediği saat aralığı.
    public TimeOnly StartTime { get; set; } = new(9, 0);

    public TimeOnly EndTime { get; set; } = new(18, 0);
}
