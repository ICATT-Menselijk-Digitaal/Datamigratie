namespace Datamigratie.Server.Features.MigrateZaken.MigrateZaak;

/// <summary>
/// The migration run a zaak is migrated in, used to group the traces and metrics of the zaken per run.
/// </summary>
public record MigrationRun(int Id, int Concurrency);
