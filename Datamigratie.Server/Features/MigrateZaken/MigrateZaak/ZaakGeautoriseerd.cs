namespace Datamigratie.Server.Features.MigrateZaken.MigrateZaak;

/// <summary>
/// The zaakeigenschap that marks a zaak with zaakspecifieke autorisatie in the e-Suite.
/// ZAC only shows such zaken to employees with the PABC application role 'zaakspecifiek_geautoriseerd'.
/// </summary>
public static class ZaakGeautoriseerd
{
    public const string EigenschapNaam = "ZAAK_GEAUTORISEERD";

    public const string Waarde = "ja";
}
