using Datamigratie.Server.Features.MigrateZaken.MigrateZaak.Models;

namespace Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.Queues.Items;

public class MigrationQueueItem
{
    public required string DetZaaktypeId { get; set; }

    public required IZakenSelector ZakenSelector { get; set; }

    /// <summary>
    /// One set of mappers per OZ zaaktype version, ordered by selectielijst year.
    /// </summary>
    public required List<ZaaktypeVersieMappers> Versies { get; set; }
}
