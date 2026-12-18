using Datamigratie.Common.Config;
using Datamigratie.Common.Services.Det;
using Datamigratie.Common.Services.Det.Models;
using Datamigratie.Common.Services.OpenZaak.Models;
using Datamigratie.Data;
using Datamigratie.Data.Entities;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.Services;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.Besluittype;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.Documentstatus;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.Documenttype;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.PdfInformatieobjecttype;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.PublicatieNiveau;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.Resultaat;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.Roltype;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.Status;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.Vertrouwelijkheid;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.ZaakGeautoriseerd;
using Datamigratie.Server.Features.MigrateZaken.MigrateZaak.Grondslag;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;

namespace Datamigratie.Tests.Server.Features.MigrateZaken.ManageMigrations.StartMigration.Services;

public class BuildMigrationQueueItemServiceTests
{
    private const string DetZaaktypeId = "zaaktype-001";
    private static readonly Uri EigenschapUrl = new("https://openzaak.example.com/catalogi/api/v1/eigenschappen/00000000-0000-0000-0000-000000000001");

    private readonly DatamigratieDbContext _context = new(new DbContextOptionsBuilder<DatamigratieDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options);

    private readonly Mock<IValidateStatusMappingsService> _status = new();
    private readonly Mock<IValidateResultaattypeMappingsService> _resultaat = new();
    private readonly Mock<IValidateDocumentstatusMappingsService> _documentstatus = new();
    private readonly Mock<IValidatePublicatieNiveauMappingsService> _publicatieNiveau = new();
    private readonly Mock<IValidateDocumenttypeMappingsService> _documenttype = new();
    private readonly Mock<IValidateVertrouwelijkheidMappingsService> _vertrouwelijkheid = new();
    private readonly Mock<IValidateBesluittypeMappingsService> _besluittype = new();
    private readonly Mock<IValidatePdfInformatieobjecttypeMappingService> _pdf = new();
    private readonly Mock<IValidateRoltypeMappingsService> _roltype = new();
    private readonly Mock<IValidateZaakGeautoriseerdEigenschapService> _zaakGeautoriseerd = new();
    private readonly Mock<IGetSelectielijstGrondslagService> _grondslag = new();

    public BuildMigrationQueueItemServiceTests()
    {
        _context.RsinConfigurations.Add(new RsinConfiguration { Rsin = "999990639" });
        _context.SaveChanges();

        // Every version is fully mapped unless a test says otherwise
        _status.Setup(s => s.ValidateAndGetStatusMappings(It.IsAny<DetZaaktypeDetail>(), It.IsAny<Guid>())).ReturnsAsync((true, []));
        _resultaat.Setup(s => s.ValidateAndGetResultaattypeMappings(It.IsAny<DetZaaktypeDetail>(), It.IsAny<Guid>())).ReturnsAsync((true, []));
        _documentstatus.Setup(s => s.ValidateAndGetDocumentstatusMappings()).ReturnsAsync((true, []));
        _publicatieNiveau.Setup(s => s.ValidateAndGetPublicatieNiveauMappings(It.IsAny<DetZaaktypeDetail>(), It.IsAny<Guid>())).ReturnsAsync((true, []));
        _documenttype.Setup(s => s.ValidateAndGetDocumenttypeMappings(It.IsAny<DetZaaktypeDetail>(), It.IsAny<Guid>())).ReturnsAsync((true, []));
        _vertrouwelijkheid.Setup(s => s.ValidateAndGetVertrouwelijkheidMappings(It.IsAny<DetZaaktypeDetail>(), It.IsAny<Guid>())).ReturnsAsync((true, []));
        _besluittype.Setup(s => s.ValidateAndGetBesluittypeMappings(It.IsAny<DetZaaktypeDetail>(), It.IsAny<Guid>())).ReturnsAsync((true, []));
        _pdf.Setup(s => s.ValidateAndGetPdfInformatieobjecttypeMapping(It.IsAny<DetZaaktypeDetail>(), It.IsAny<Guid>()))
            .ReturnsAsync((true, new Uri("https://openzaak.example.com/catalogi/api/v1/informatieobjecttypen/1")));
        _roltype.Setup(s => s.ValidateAndGetRoltypeMappings(It.IsAny<string>(), It.IsAny<Guid>())).ReturnsAsync((true, []));
        _zaakGeautoriseerd.Setup(s => s.ValidateAndGetEigenschap(It.IsAny<Uri>())).ReturnsAsync((true, EigenschapUrl));
        _grondslag.Setup(s => s.GetAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<IReadOnlyDictionary<string, Uri>>()))
            .ReturnsAsync(new SelectielijstGrondslag { ProcestypeNummer = 6, SelectielijstklassePerDetResultaat = new Dictionary<string, string>() });
    }

    private BuildMigrationQueueItemService CreateService()
    {
        var det = new Mock<IDetApiClient>();
        det.Setup(c => c.GetZaaktypeDetail(DetZaaktypeId)).ReturnsAsync(new DetZaaktypeDetail
        {
            Naam = DetZaaktypeId,
            Omschrijving = "Test zaaktype",
            FunctioneleIdentificatie = DetZaaktypeId
        });

        return new BuildMigrationQueueItemService(
            _context,
            det.Object,
            _status.Object,
            _resultaat.Object,
            _documentstatus.Object,
            _publicatieNiveau.Object,
            _documenttype.Object,
            _vertrouwelijkheid.Object,
            _besluittype.Object,
            _pdf.Object,
            _roltype.Object,
            _zaakGeautoriseerd.Object,
            _grondslag.Object,
            Options.Create(new OpenZaakApiOptions { BaseUrl = "https://openzaak.example.com/" }));
    }

    [Fact]
    public async Task ValidateAndBuildAsync_Throws_WhenDetZaaktypeIsNotMapped()
    {
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService().ValidateAndBuildAsync(DetZaaktypeId, Mock.Of<IZakenSelector>()));

        Assert.Contains("No zaaktype mapping found", exception.Message);
    }

    [Fact]
    public async Task ValidateAndBuildAsync_BuildsMappersForTheVersion()
    {
        var versie = _context.AddZaaktypenMappingWithVersie(DetZaaktypeId);

        var queueItem = await CreateService().ValidateAndBuildAsync(DetZaaktypeId, Mock.Of<IZakenSelector>());

        var versieMappers = Assert.Single(queueItem.Versies);
        Assert.Equal(versie.SelectielijstJaar, versieMappers.SelectielijstJaar);
        Assert.Equal(versie.OzZaaktypeVersieId, versieMappers.OzZaaktypeVersieId);
        _status.Verify(s => s.ValidateAndGetStatusMappings(It.IsAny<DetZaaktypeDetail>(), versie.Id));
    }

    [Fact]
    public async Task ValidateAndBuildAsync_GetsTheGrondslagOfTheVersion_WithItsResultaattypeMappings()
    {
        var versie = _context.AddZaaktypenMappingWithVersie(DetZaaktypeId);
        var resultaattypeMappings = new Dictionary<string, Uri> { ["Ingewilligd"] = new("https://openzaak.example.com/catalogi/api/v1/resultaattypen/1") };
        var grondslag = new SelectielijstGrondslag { ProcestypeNummer = 6, SelectielijstklassePerDetResultaat = new Dictionary<string, string> { ["Ingewilligd"] = "6.1" } };
        _resultaat.Setup(s => s.ValidateAndGetResultaattypeMappings(It.IsAny<DetZaaktypeDetail>(), versie.Id)).ReturnsAsync((true, resultaattypeMappings));
        _grondslag.Setup(s => s.GetAsync(versie.OzZaaktypeVersieId, versie.SelectielijstJaar, resultaattypeMappings)).ReturnsAsync(grondslag);

        var queueItem = await CreateService().ValidateAndBuildAsync(DetZaaktypeId, Mock.Of<IZakenSelector>());

        Assert.Same(grondslag, Assert.Single(queueItem.Versies).Grondslag);
    }

    [Fact]
    public async Task ValidateAndBuildAsync_BuildsMappersForEveryVersion_OrderedByYear()
    {
        var versie2020 = _context.AddZaaktypenMappingWithVersie(DetZaaktypeId);
        var versie2017 = _context.AddVersie(versie2020.ZaaktypenMappingId, 2017);

        var queueItem = await CreateService().ValidateAndBuildAsync(DetZaaktypeId, Mock.Of<IZakenSelector>());

        Assert.Equal([2017, 2020], queueItem.Versies.Select(v => v.SelectielijstJaar));
        Assert.Equal([versie2017.OzZaaktypeVersieId, versie2020.OzZaaktypeVersieId], queueItem.Versies.Select(v => v.OzZaaktypeVersieId));
    }

    [Fact]
    public async Task ValidateAndBuildAsync_Throws_NamingTheYear_WhenAVersionIsNotFullyMapped()
    {
        var versie2020 = _context.AddZaaktypenMappingWithVersie(DetZaaktypeId);
        var versie2017 = _context.AddVersie(versie2020.ZaaktypenMappingId, 2017);
        _status.Setup(s => s.ValidateAndGetStatusMappings(It.IsAny<DetZaaktypeDetail>(), versie2017.Id)).ReturnsAsync((false, []));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService().ValidateAndBuildAsync(DetZaaktypeId, Mock.Of<IZakenSelector>()));

        Assert.Contains("Not all DET statuses", exception.Message);
        Assert.Contains("selectielijst year 2017", exception.Message);
    }

    [Fact]
    public async Task ValidateAndBuildAsync_UsesTheEigenschapOfTheZaaktypeVersion()
    {
        var versie = _context.AddZaaktypenMappingWithVersie(DetZaaktypeId);

        var queueItem = await CreateService().ValidateAndBuildAsync(DetZaaktypeId, Mock.Of<IZakenSelector>());

        Assert.Equal(EigenschapUrl, Assert.Single(queueItem.Versies).ZaakGeautoriseerdEigenschapUrl);
        _zaakGeautoriseerd.Verify(s => s.ValidateAndGetEigenschap(
            new Uri($"https://openzaak.example.com/catalogi/api/v1/zaaktypen/{versie.OzZaaktypeVersieId}")));
    }

    [Fact]
    public async Task ValidateAndBuildAsync_Throws_NamingTheYearAndEigenschap_WhenTheZaaktypeLacksTheEigenschap()
    {
        var versie2020 = _context.AddZaaktypenMappingWithVersie(DetZaaktypeId);
        var versie2017 = _context.AddVersie(versie2020.ZaaktypenMappingId, 2017);
        _zaakGeautoriseerd.Setup(s => s.ValidateAndGetEigenschap(
                new Uri($"https://openzaak.example.com/catalogi/api/v1/zaaktypen/{versie2017.OzZaaktypeVersieId}")))
            .ReturnsAsync((false, null));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService().ValidateAndBuildAsync(DetZaaktypeId, Mock.Of<IZakenSelector>()));

        Assert.Contains("ZAAK_GEAUTORISEERD", exception.Message);
        Assert.Contains("selectielijstjaar 2017", exception.Message);
    }
}
