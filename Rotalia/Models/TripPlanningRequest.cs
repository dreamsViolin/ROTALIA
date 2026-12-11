using System.ComponentModel.DataAnnotations;

namespace Rotalia.Models;

public class TripPlanningRequest
{
    [Required(ErrorMessage = "Lütfen bir şehir seçin.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir şehir seçin.")]
    public int? CityId { get; set; }

    public string? CityName { get; set; }

    [Required(ErrorMessage = "Lütfen gezi tarihini seçin.")]
    public DateTime? TripDate { get; set; }

    [Required(ErrorMessage = "Lütfen başlangıç konumunu girin.")]
    [StringLength(200, ErrorMessage = "Konum en fazla 200 karakter olabilir.")]
    public string? StartingLocation { get; set; }
}