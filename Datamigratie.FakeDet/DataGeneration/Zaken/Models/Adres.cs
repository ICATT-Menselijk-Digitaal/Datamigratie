using System.Text.Json.Serialization;

namespace Datamigratie.FakeDet.DataGeneration.Zaken.Models;

public record Adres
{
    [JsonPropertyName("type")]
    public required AdresType Type { get; init; }

    [JsonPropertyName("straatnaam")]
    public string? Straatnaam { get; init; }

    [JsonPropertyName("postcode")]
    public string? Postcode { get; init; }

    [JsonPropertyName("plaatsnaam")]
    public string? Plaatsnaam { get; init; }

    [JsonPropertyName("huisletter")]
    public string? Huisletter { get; init; }

    [JsonPropertyName("huisnummer")]
    public int? Huisnummer { get; init; }

    [JsonPropertyName("huisnummertoevoeging")]
    public string? Huisnummertoevoeging { get; init; }

    [JsonPropertyName("buitenlandsAdres")]
    public required bool BuitenlandsAdres { get; init; }

    [JsonPropertyName("land")]
    public Land? Land { get; init; }
}

/// <summary>
/// Same shape as DetLand in Datamigratie.Common, which the zaken are read back into.
/// </summary>
public record Land
{
    [JsonPropertyName("naam")]
    public required string Naam { get; init; }

    [JsonPropertyName("omschrijving")]
    public string? Omschrijving { get; init; }

    [JsonPropertyName("actief")]
    public required bool Actief { get; init; }

    [JsonPropertyName("gbaCode")]
    public required string GbaCode { get; init; }
}
