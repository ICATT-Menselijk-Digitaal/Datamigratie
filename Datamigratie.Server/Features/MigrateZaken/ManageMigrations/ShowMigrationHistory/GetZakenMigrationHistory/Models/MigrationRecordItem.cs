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
    public DateTime ProcessedAt { get; set; }
}
