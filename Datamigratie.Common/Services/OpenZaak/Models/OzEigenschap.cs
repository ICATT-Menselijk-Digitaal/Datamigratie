using System.Text.Json.Serialization;

namespace Datamigratie.Common.Services.OpenZaak.Models
{
    /// <summary>
    /// An eigenschap of a zaaktype in the catalogi API.
    /// </summary>
    public class OzEigenschap
    {
        public required string Url { get; set; }

        public required string Naam { get; set; }

        public required string Zaaktype { get; set; }
    }

    /// <summary>
    /// Adds an eigenschap with a value to a zaak (a "zaakeigenschap").
    /// </summary>
    public class CreateOzZaakeigenschapRequest
    {
        [JsonPropertyName("zaak")]
        public required Uri Zaak { get; set; }

        [JsonPropertyName("eigenschap")]
        public required Uri Eigenschap { get; set; }

        [JsonPropertyName("waarde")]
        public required string Waarde { get; set; }
    }
}
