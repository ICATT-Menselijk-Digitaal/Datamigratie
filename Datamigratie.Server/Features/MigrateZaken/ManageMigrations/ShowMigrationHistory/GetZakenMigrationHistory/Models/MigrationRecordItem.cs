namespace Datamigratie.Server.Features.MigrateZaken.ManageMigrations.ShowMigrationHistory.GetZakenMigrationHistory.Models;

public class MigrationRecordItem
{
    public int Id { get; set; }
    public required string DetZaaknummer { get; set; }
    public string? OzZaaknummer { get; set; }
    public bool IsSuccessful { get; set; }
    public string? ErrorTitle { get; set; }
    public string? ErrorDetails { get; set; }
    public int? StatusCode { get; set; }

    /// <summary>
    /// The selectielijst year of the zaaktype version the zaak was migrated with; null when the zaak failed before a version was chosen.
    /// </summary>
    public int? SelectielijstJaar { get; set; }

    /// <summary>
    /// Whether the zaak has zaakspecifieke autorisatie in the e-Suite and got the zaakeigenschap ZAAK_GEAUTORISEERD.
    /// </summary>
    public bool GeautoriseerdVoorMedewerkers { get; set; }

    /// <summary>
    /// The e-Suite usernames authorised for the zaak; empty when there are none.
    /// </summary>
    public List<string> GeautoriseerdeMedewerkers { get; set; } = [];
    public DateTime ProcessedAt { get; set; }
}
