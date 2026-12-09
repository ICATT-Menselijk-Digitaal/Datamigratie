namespace Datamigratie.Server.Features.MigrateZaken.MigrateZaak.Grondslag;

/// <summary>
/// The selectielijst data of one OZ zaaktype version, used to check the selectielijst item of each zaak.
/// </summary>
public class SelectielijstGrondslag
{
    /// <summary>
    /// The procestype nummer of the OZ zaaktype version, e.g. 6. Must equal the domein of the selectielijst item.
    /// </summary>
    public required int ProcestypeNummer { get; init; }

    /// <summary>
    /// The volledigNummer of the selectielijstklasse (e.g. "6.1") of the mapped OZ resultaattype, per DET resultaat naam.
    /// Must equal the nummer of the selectielijst item.
    /// </summary>
    public required IReadOnlyDictionary<string, string> SelectielijstklassePerDetResultaat { get; init; }
}
