using Rotalia.Models;

namespace Rotalia.Services;

public class TripPlanningState
{
    public TripPlanningRequest Request { get; } = new();
    public List<GooglePlaceResult> SelectedPlaces { get; } = new();
}