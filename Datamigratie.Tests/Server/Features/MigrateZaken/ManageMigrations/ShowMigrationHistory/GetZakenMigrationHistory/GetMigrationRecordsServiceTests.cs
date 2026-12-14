using Datamigratie.Data;
using Datamigratie.Data.Entities;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.ShowMigrationHistory.GetZakenMigrationHistory.Services;
using Microsoft.EntityFrameworkCore;

namespace Datamigratie.Tests.Server.Features.MigrateZaken.ManageMigrations.ShowMigrationHistory.GetZakenMigrationHistory;

public class GetMigrationRecordsServiceTests
{
    [Fact]
    public async Task GetMigrationRecords_ReturnsTheSelectielijstJaarOfEachZaak()
    {
        await using var context = new DatamigratieDbContext(new DbContextOptionsBuilder<DatamigratieDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        var migration = new Migration { DetZaaktypeId = "zaaktype-001" };
        context.Migrations.Add(migration);
        await context.SaveChangesAsync();
        context.MigrationRecords.AddRange(
            new MigrationRecord { MigrationId = migration.Id, DetZaaknummer = "zaak-001", IsSuccessful = true, SelectielijstJaar = 2017, OzZaaktypeVersieId = Guid.NewGuid() },
            // failed before a zaaktype version was chosen
            new MigrationRecord { MigrationId = migration.Id, DetZaaknummer = "zaak-002", IsSuccessful = false });
        await context.SaveChangesAsync();

        var records = await new GetMigrationRecordsService(context).GetMigrationRecords(migration.Id);

        Assert.Equal([2017, null], records.Select(r => r.SelectielijstJaar));
    }
}
