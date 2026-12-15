using Datamigratie.Data;
using Datamigratie.Server.Features.Map.ZaaktypeMapping.MapZaaktypen.ShowDetToOzZaaktypeMapping;
using Microsoft.EntityFrameworkCore;

namespace Datamigratie.Tests.Server.Features.Map.ZaaktypeMapping.MapZaaktypen.ShowDetToOzZaaktypeMapping;

public class ShowZaaktypenMappingServiceTests
{
    private const string DetZaaktypeId = "zaaktype-001";

    private readonly DatamigratieDbContext _context = new(new DbContextOptionsBuilder<DatamigratieDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options);

    [Fact]
    public async Task GetZaaktypenMapping_ReturnsNull_WhenNoMappingExists()
    {
        var result = await new ShowZaaktypenMappingService(_context).GetZaaktypenMapping(DetZaaktypeId);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetZaaktypenMapping_ReturnsVersionsNewestSelectielijstJaarFirst()
    {
        var versie2020 = _context.AddZaaktypenMappingWithVersie(DetZaaktypeId);
        var versie2017 = _context.AddVersie(versie2020.ZaaktypenMappingId, 2017);
        var versie2024 = _context.AddVersie(versie2020.ZaaktypenMappingId, 2024);
        _context.AddZaaktypenMappingWithVersie("other-zaaktype");

        var result = await new ShowZaaktypenMappingService(_context).GetZaaktypenMapping(DetZaaktypeId);

        Assert.NotNull(result);
        Assert.Equal(versie2020.ZaaktypenMappingId, result.Id);
        Assert.Equal("ZT-001", result.OzZaaktypeIdentificatie);
        Assert.Equal([versie2024.Id, versie2020.Id, versie2017.Id], result.Versies.Select(v => v.Id));
        Assert.Equal([2024, 2020, 2017], result.Versies.Select(v => v.SelectielijstJaar));
        Assert.Equal(versie2024.OzZaaktypeVersieId, result.Versies[0].OzZaaktypeVersieId);
    }
}
