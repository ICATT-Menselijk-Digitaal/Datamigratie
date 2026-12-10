using Datamigratie.FakeDet.DataGeneration.Zaken.Fakers;
using Datamigratie.FakeDet.DataGeneration.Zaken.Models;

namespace Datamigratie.FakeDet.DataGeneration.Zaken;

using Zaaktype = Catalogi.Models.Zaaktype;

/// <summary>
/// Fixed zaken to test migrating per zaaktype version (selectielijst 2017 / 2020) and the grondslag checks.
/// Each zaaknummer names its case, so the migration log reads like a test report.
/// </summary>
/// <remarks>
/// Expects an OpenZaak zaaktype with a version for 2017 and one for 2020, both procestype 6 "Verzoeken behandelen",
/// with these resultaattypen and selectielijstklassen:
/// <list type="bullet">
/// <item>Verleend: 6.1 (2017 and 2020)</item>
/// <item>Geweigerd: 6.2.1 (2017), 6.2 (2020)</item>
/// <item>Afgebroken: 6.3 (2017 and 2020)</item>
/// </list>
/// </remarks>
public static class SelectielijstScenario
{
    public const string ZaaktypeIdentificatie = "DMT-SELECTIELIJST";

    private const string Verleend = "Verleend";
    private const string Geweigerd = "Geweigerd";
    private const string Afgebroken = "Afgebroken";

    /// <param name="Code">Short description of the case, part of the zaaknummer. At most 19 characters: DMT names the zaakgegevens PDF
    /// "zaakgegevens-{zaaknummer}" and OpenZaak allows 40 characters for its identificatie</param>
    /// <param name="SelectielijstItemNaam">The selectielijst item as e-Suite exports it</param>
    /// <param name="Resultaat">Name of the resultaat of the zaak, null for none</param>
    /// <param name="Open">An open zaak is not selected for migration</param>
    private record Geval(string Code, string? SelectielijstItemNaam, string? Resultaat, bool Open = false);

    private static readonly IReadOnlyList<Geval> Gevallen =
    [
        // migrated
        new("01-OK17-VERLEEND", "6.1 2017 Ingewilligd", Verleend),
        new("02-OK20-VERLEEND", "6.1 2020 Ingewilligd", Verleend),
        new("03-OK17-3-NIVEAUS", "6.2.1 2017 Afgewezen", Geweigerd),
        new("04-OK20-GEWEIGERD", "6.2 2020 Afgewezen", Geweigerd),
        new("05-OK17-AFGEBROKEN", "6.3 2017 Afgebroken", Afgebroken),
        new("06-OK20-AFGEBROKEN", "6.3 2020 Afgebroken", Afgebroken),

        // selectielijst item can't be read
        new("07-FOUT-GEEN-ITEM", null, Verleend),
        new("08-FOUT-GEEN-NUMMER", "Ingewilligd 2017", Verleend),
        new("09-FOUT-GEEN-SUBDOM", "6 2017 Ingewilligd", Verleend),
        new("10-FOUT-GEEN-JAAR", "6.1 Ingewilligd", Verleend),

        // selectielijst item doesn't fit the OpenZaak zaaktype
        new("11-FOUT-JAAR-2012", "6.1 2012 Ingewilligd", Verleend),
        new("12-FOUT-DOMEIN-7", "7.1 2017 Ingewilligd", Verleend),
        new("13-FOUT-GEEN-RESULT", "6.1 2017 Ingewilligd", null),
        new("14-FOUT-NIET-GEMAPT", "6.1 2017 Ingewilligd", "Vervallen"),
        new("15-FOUT-ANDERE-KLAS", "6.2 2017 Afgewezen", Geweigerd),

        // not selected for migration
        new("16-OPEN", "6.1 2017 Ingewilligd", Verleend, Open: true),
    ];

    public static List<Zaak> Generate(ZaakFaker faker, Zaaktype zaaktype) =>
        Gevallen.Select(geval => Generate(faker, zaaktype, geval)).ToList();

    private static Zaak Generate(ZaakFaker faker, Zaaktype zaaktype, Geval geval)
    {
        var zaak = faker.GenerateZaak(zaaktype, $"SL-{geval.Code}{ZaakFaker.TestSuffix}", afgerond: !geval.Open);

        return zaak with
        {
            Resultaat = geval.Resultaat is null
                ? null
                : new ZaakResultaat
                {
                    Naam = geval.Resultaat,
                    Actief = true,
                    Uitwisselingscode = geval.Resultaat.ToUpperInvariant()
                },
            ArchiveerGegevens = (zaak.ArchiveerGegevens ?? new ArchiveerGegevens()) with
            {
                SelectielijstItemNaam = geval.SelectielijstItemNaam
            }
        };
    }
}
