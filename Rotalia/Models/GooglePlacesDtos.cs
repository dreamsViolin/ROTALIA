using System.Text.Json.Serialization;

namespace Rotalia.Models
{
    public class GoogleTextSearchRequest
    {
        [JsonPropertyName("textQuery")]
        public string TextQuery { get; set; } = string.Empty;

        [JsonPropertyName("languageCode")]
        public string LanguageCode { get; set; } = "tr";

        [JsonPropertyName("regionCode")]
        public string RegionCode { get; set; } = "TR";

        [JsonPropertyName("pageSize")]
        public int PageSize { get; set; } = 5;
    }

    public class GoogleTextSearchResponse
    {
        [JsonPropertyName("places")]
        public List<GooglePlaceDto> Places { get; set; } = new();
    }

    public class GooglePlaceDto
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("displayName")]
        public GoogleLocalizedText? DisplayName { get; set; }

        [JsonPropertyName("formattedAddress")]
        public string? FormattedAddress { get; set; }

        [JsonPropertyName("primaryType")]
        public string? PrimaryType { get; set; }

        [JsonPropertyName("types")]
        public List<string> Types { get; set; } = new();

        [JsonPropertyName("location")]
        public GoogleLatLng? Location { get; set; }

        [JsonPropertyName("rating")]
        public double? Rating { get; set; }

        [JsonPropertyName("regularOpeningHours")]
        public GoogleOpeningHours? RegularOpeningHours { get; set; }

        [JsonPropertyName("editorialSummary")]
        public GoogleLocalizedText? EditorialSummary { get; set; }

        [JsonPropertyName("photos")]
        public List<GooglePhotoDto> Photos { get; set; } = new();

        [JsonPropertyName("websiteUri")]
        public string? WebsiteUri { get; set; }

        [JsonPropertyName("parkingOptions")]
        public GoogleParkingOptions? ParkingOptions { get; set; }
    }

    public class GoogleLocalizedText
    {
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;
    }

    public class GoogleLatLng
    {
        [JsonPropertyName("latitude")]
        public double Latitude { get; set; }

        [JsonPropertyName("longitude")]
        public double Longitude { get; set; }
    }

    public class GoogleOpeningHours
    {
        [JsonPropertyName("weekdayDescriptions")]
        public List<string> WeekdayDescriptions { get; set; } = new();
    }

    public class GooglePhotoDto
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("authorAttributions")]
        public List<GoogleAuthorAttribution> AuthorAttributions { get; set; } = new();
    }

    public class GoogleAuthorAttribution
    {
        [JsonPropertyName("displayName")]
        public string DisplayName { get; set; } = string.Empty;

        [JsonPropertyName("uri")]
        public string Uri { get; set; } = string.Empty;
    }

    public class GooglePlacePhotoResponse
    {
        public byte[] Bytes { get; set; } = Array.Empty<byte>();
        public string ContentType { get; set; } = "image/jpeg";
    }

    public class GoogleParkingOptions
    {
        [JsonPropertyName("freeParkingLot")]
        public bool? FreeParkingLot { get; set; }

        [JsonPropertyName("paidParkingLot")]
        public bool? PaidParkingLot { get; set; }

        [JsonPropertyName("freeStreetParking")]
        public bool? FreeStreetParking { get; set; }

        [JsonPropertyName("paidStreetParking")]
        public bool? PaidStreetParking { get; set; }

        [JsonPropertyName("freeGarageParking")]
        public bool? FreeGarageParking { get; set; }

        [JsonPropertyName("paidGarageParking")]
        public bool? PaidGarageParking { get; set; }

        public bool? GetParkingStatus()
        {
            bool?[] options =
            {
                FreeParkingLot,
                PaidParkingLot,
                FreeStreetParking,
                PaidStreetParking,
                FreeGarageParking,
                PaidGarageParking
            };

            if (options.Any(o => o == true))
            {
                return true;
            }

            if (options.Any(o => o == false))
            {
                return false;
            }

            return null;
        }
    }

    public class GooglePlaceResult
    {
        public string GooglePlaceId { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public Place Place { get; set; } = null!;
        public List<string> PhotoReferences { get; set; } = new();
        public bool? ParkingAvailable { get; set; }
    }
}

