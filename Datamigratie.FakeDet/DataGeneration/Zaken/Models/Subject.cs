using System.Text.Json.Serialization;

namespace Datamigratie.FakeDet.DataGeneration.Zaken.Models;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "subjecttype")]
[JsonDerivedType(typeof(Persoon), "persoon")]
[JsonDerivedType(typeof(Bedrijf), "bedrijf")]
/// <summary>
/// Same shape as DetSubject in Datamigratie.Common, which the zaken are read back into.
/// </summary>
public abstract record Subject
{
    [JsonPropertyName("telefoonnummer")]
    public string? Telefoonnummer { get; init; }

    [JsonPropertyName("telefoonnummerAlternatief")]
    public string? TelefoonnummerAlternatief { get; init; }

    [JsonPropertyName("rekeningnummer")]
    public string? Rekeningnummer { get; init; }

    [JsonPropertyName("emailadres")]
    public string? Emailadres { get; init; }

    [JsonPropertyName("ontvangenZaakNotificaties")]
    public bool? OntvangenZaakNotificaties { get; init; }

    [JsonPropertyName("toestemmingZaakNotificatiesAlleenDigitaal")]
    public bool? ToestemmingZaakNotificatiesAlleenDigitaal { get; init; }

    [JsonPropertyName("handmatigToegevoegd")]
    public required bool HandmatigToegevoegd { get; init; }

    [JsonPropertyName("adressen")]
    public IReadOnlyList<Adres>? Adressen { get; init; }
}

public record Persoon : Subject
{
    [JsonPropertyName("burgerServiceNummer")]
    public string? BurgerServiceNummer { get; init; }

    [JsonPropertyName("voornamen")]
    public string? Voornamen { get; init; }

    [JsonPropertyName("voorvoegsel")]
    public string? Voorvoegsel { get; init; }

    [JsonPropertyName("geslachtsNaam")]
    public required string GeslachtsNaam { get; init; }

    [JsonPropertyName("geslacht")]
    public Geslacht? Geslacht { get; init; }

    [JsonPropertyName("geboortedatum")]
    public DateOnly? Geboortedatum { get; init; }

    [JsonPropertyName("geblokkeerd")]
    public bool Geblokkeerd { get; init; }

    [JsonPropertyName("curateleRegister")]
    public bool CurateleRegister { get; init; }

    [JsonPropertyName("inOnderzoek")]
    public bool InOnderzoek { get; init; }

    [JsonPropertyName("beperkingVerstrekking")]
    public bool BeperkingVerstrekking { get; init; }

    [JsonPropertyName("afnemerIndicatie")]
    public bool AfnemerIndicatie { get; init; }
}

public record Bedrijf : Subject
{
    [JsonPropertyName("kvkNummer")]
    public string? KvkNummer { get; init; }

    [JsonPropertyName("vestigingsnummer")]
    public string? Vestigingsnummer { get; init; }

    [JsonPropertyName("bedrijfsnaam")]
    public required string Bedrijfsnaam { get; init; }

    [JsonPropertyName("rechtsvorm")]
    public Rechtsvorm? Rechtsvorm { get; init; }

    [JsonPropertyName("inSurceance")]
    public bool InSurceance { get; init; }

    [JsonPropertyName("failliet")]
    public bool Failliet { get; init; }

    [JsonPropertyName("ingangsdatum")]
    public required DateOnly Ingangsdatum { get; init; }

    [JsonPropertyName("vestigingstype")]
    public required string Vestigingstype { get; init; }
}

public record Rechtsvorm
{
    [JsonPropertyName("naam")]
    public required string Naam { get; init; }

    [JsonPropertyName("actief")]
    public bool Actief { get; init; } = true;

    [JsonPropertyName("code")]
    public required string Code { get; init; }
}
