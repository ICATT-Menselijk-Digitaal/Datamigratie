using Datamigratie.Common.Config;
using Datamigratie.Common.Services.Det.Models;
using Datamigratie.Common.Services.OpenZaak.Models;
using Datamigratie.Data;
using Datamigratie.Data.Entities;
using Datamigratie.Server.Constants;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.Besluittype;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.Documenttype;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.PdfInformatieobjecttype;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.PublicatieNiveau;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.Resultaat;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.Status;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.Vertrouwelijkheid;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Datamigratie.Tests.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings;

/// <summary>
/// Every zaaktype version has its own mappings: validating a version only uses the mappings of that version,
/// never those of another version of the same zaaktype.
/// </summary>
public class ValidateMappingsPerVersieTests
{
    private const string BaseUrl = "https://openzaak.example.com/";
    private const string DetNaam = "Naam";

    private static readonly IOptions<OpenZaakApiOptions> OpenZaakOptions = Options.Create(new OpenZaakApiOptions { BaseUrl = BaseUrl });

    private static readonly DetZaaktypeDetail DetZaaktype = new()
    {
        Naam = "zaaktype-001",
        Omschrijving = "Test zaaktype",
        FunctioneleIdentificatie = "zaaktype-001",
        Statussen = [new DetStatus { Naam = DetNaam, Uitwisselingscode = "1" }],
        Resultaten = [new DetResultaattype { Resultaat = new DetResultaat { Naam = DetNaam, Actief = true } }],
        Documenttypen = [new DetZaaktypeDocumenttype { Documenttype = new DetDocumenttype { Naam = DetNaam } }],
        Besluiten = [new DetZaaktypeBesluittype { Besluittype = new DetBesluittype { Naam = DetNaam } }]
    };

    private readonly DatamigratieDbContext _context = new(new DbContextOptionsBuilder<DatamigratieDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options);

    private readonly ZaaktypeVersieMapping _versie2020;
    private readonly ZaaktypeVersieMapping _versie2017;

    public ValidateMappingsPerVersieTests()
    {
        _versie2020 = _context.AddZaaktypenMappingWithVersie();
        _versie2017 = _context.AddVersie(_versie2020.ZaaktypenMappingId, 2017);
    }

    [Fact]
    public async Task Status_UsesOnlyTheMappingsOfTheVersion()
    {
        var oz2017 = Guid.NewGuid();
        var oz2020 = Guid.NewGuid();
        _context.StatusMappings.AddRange(
            new StatusMapping { ZaaktypeVersieMappingId = _versie2017.Id, DetStatusNaam = DetNaam, OzStatustypeId = oz2017 },
            new StatusMapping { ZaaktypeVersieMappingId = _versie2020.Id, DetStatusNaam = DetNaam, OzStatustypeId = oz2020 });
        await _context.SaveChangesAsync();
        var service = new ValidateStatusMappingsService(_context, OpenZaakOptions);

        var (isValid, mappings) = await service.ValidateAndGetStatusMappings(DetZaaktype, _versie2020.Id);

        Assert.True(isValid);
        Assert.Equal(new Uri($"{BaseUrl}catalogi/api/v1/statustypen/{oz2020}"), Assert.Single(mappings).Value);
        Assert.False((await service.ValidateAndGetStatusMappings(DetZaaktype, Guid.NewGuid())).IsValid);
    }

    [Fact]
    public async Task Resultaattype_UsesOnlyTheMappingsOfTheVersion()
    {
        var oz2017 = Guid.NewGuid();
        var oz2020 = Guid.NewGuid();
        _context.ResultaattypeMappings.AddRange(
            new ResultaattypeMapping { ZaaktypeVersieMappingId = _versie2017.Id, DetResultaattypeNaam = DetNaam, OzResultaattypeId = oz2017 },
            new ResultaattypeMapping { ZaaktypeVersieMappingId = _versie2020.Id, DetResultaattypeNaam = DetNaam, OzResultaattypeId = oz2020 });
        await _context.SaveChangesAsync();
        var service = new ValidateResultaattypeMappingsService(_context, OpenZaakOptions);

        var (isValid, mappings) = await service.ValidateAndGetResultaattypeMappings(DetZaaktype, _versie2020.Id);

        Assert.True(isValid);
        Assert.Equal(new Uri($"{BaseUrl}catalogi/api/v1/resultaattypen/{oz2020}"), Assert.Single(mappings).Value);
        Assert.False((await service.ValidateAndGetResultaattypeMappings(DetZaaktype, Guid.NewGuid())).IsValid);
    }

    [Fact]
    public async Task Documenttype_UsesOnlyTheMappingsOfTheVersion()
    {
        const string oz2017 = $"{BaseUrl}catalogi/api/v1/informatieobjecttypen/2017";
        const string oz2020 = $"{BaseUrl}catalogi/api/v1/informatieobjecttypen/2020";
        _context.DocumenttypeMappings.AddRange(
            new DocumenttypeMapping { ZaaktypeVersieMappingId = _versie2017.Id, DetDocumenttypeNaam = DetNaam, OzInformatieobjecttypeUrl = oz2017 },
            new DocumenttypeMapping { ZaaktypeVersieMappingId = _versie2020.Id, DetDocumenttypeNaam = DetNaam, OzInformatieobjecttypeUrl = oz2020 });
        await _context.SaveChangesAsync();
        var service = new ValidateDocumenttypeMappingsService(_context, NullLogger<ValidateDocumenttypeMappingsService>.Instance);

        var (isValid, mappings) = await service.ValidateAndGetDocumenttypeMappings(DetZaaktype, _versie2020.Id);

        Assert.True(isValid);
        Assert.Equal(new Uri(oz2020), Assert.Single(mappings).Value);
        Assert.False((await service.ValidateAndGetDocumenttypeMappings(DetZaaktype, Guid.NewGuid())).IsValid);
    }

    [Fact]
    public async Task PublicatieNiveau_UsesOnlyTheMappingsOfTheVersion()
    {
        foreach (var niveau in MappingConstants.PublicatieNiveau.Options)
        {
            _context.PublicatieNiveauMappings.AddRange(
                new PublicatieNiveauMapping { ZaaktypeVersieMappingId = _versie2017.Id, DetPublicatieNiveau = niveau.Id, OzVertrouwelijkheidaanduiding = nameof(DocumentVertrouwelijkheidaanduiding.geheim) },
                new PublicatieNiveauMapping { ZaaktypeVersieMappingId = _versie2020.Id, DetPublicatieNiveau = niveau.Id, OzVertrouwelijkheidaanduiding = nameof(DocumentVertrouwelijkheidaanduiding.openbaar) });
        }
        await _context.SaveChangesAsync();
        var service = new ValidatePublicatieNiveauMappingsService(_context, NullLogger<ValidatePublicatieNiveauMappingsService>.Instance);

        var (isValid, mappings) = await service.ValidateAndGetPublicatieNiveauMappings(DetZaaktype, _versie2020.Id);

        Assert.True(isValid);
        Assert.Equal(MappingConstants.PublicatieNiveau.Options.Length, mappings.Count);
        Assert.All(mappings.Values, v => Assert.Equal(DocumentVertrouwelijkheidaanduiding.openbaar, v));
        Assert.False((await service.ValidateAndGetPublicatieNiveauMappings(DetZaaktype, Guid.NewGuid())).IsValid);
    }

    [Fact]
    public async Task Vertrouwelijkheid_UsesOnlyTheMappingsOfTheVersion()
    {
        foreach (var vertrouwelijk in new[] { true, false })
        {
            _context.VertrouwelijkheidMappings.AddRange(
                new VertrouwelijkheidMapping { ZaaktypeVersieMappingId = _versie2017.Id, DetVertrouwelijkheid = vertrouwelijk, OzVertrouwelijkheidaanduiding = nameof(ZaakVertrouwelijkheidaanduiding.geheim) },
                new VertrouwelijkheidMapping { ZaaktypeVersieMappingId = _versie2020.Id, DetVertrouwelijkheid = vertrouwelijk, OzVertrouwelijkheidaanduiding = nameof(ZaakVertrouwelijkheidaanduiding.openbaar) });
        }
        await _context.SaveChangesAsync();
        var service = new ValidateVertrouwelijkheidMappingsService(_context);

        var (isValid, mappings) = await service.ValidateAndGetVertrouwelijkheidMappings(DetZaaktype, _versie2020.Id);

        Assert.True(isValid);
        Assert.Equal(2, mappings.Count);
        Assert.All(mappings.Values, v => Assert.Equal(ZaakVertrouwelijkheidaanduiding.openbaar, v));
        Assert.False((await service.ValidateAndGetVertrouwelijkheidMappings(DetZaaktype, Guid.NewGuid())).IsValid);
    }

    [Fact]
    public async Task Besluittype_UsesOnlyTheMappingsOfTheVersion()
    {
        var oz2017 = Guid.NewGuid();
        var oz2020 = Guid.NewGuid();
        _context.BesluittypeMappings.AddRange(
            new BesluittypeMapping { ZaaktypeVersieMappingId = _versie2017.Id, DetBesluittypeNaam = DetNaam, OzBesluittypeId = oz2017 },
            new BesluittypeMapping { ZaaktypeVersieMappingId = _versie2020.Id, DetBesluittypeNaam = DetNaam, OzBesluittypeId = oz2020 });
        await _context.SaveChangesAsync();
        var service = new ValidateBesluittypeMappingsService(_context, OpenZaakOptions);

        var (isValid, mappings) = await service.ValidateAndGetBesluittypeMappings(DetZaaktype, _versie2020.Id);

        Assert.True(isValid);
        Assert.Equal(new Uri($"{BaseUrl}catalogi/api/v1/besluittypen/{oz2020}"), Assert.Single(mappings).Value);
        Assert.False((await service.ValidateAndGetBesluittypeMappings(DetZaaktype, Guid.NewGuid())).IsValid);
    }

    [Fact]
    public async Task PdfInformatieobjecttype_UsesOnlyTheMappingOfTheVersion()
    {
        var oz2017 = Guid.NewGuid();
        var oz2020 = Guid.NewGuid();
        _context.PdfInformatieobjecttypeMappings.AddRange(
            new PdfInformatieobjecttypeMapping { ZaaktypeVersieMappingId = _versie2017.Id, OzInformatieobjecttypeId = oz2017 },
            new PdfInformatieobjecttypeMapping { ZaaktypeVersieMappingId = _versie2020.Id, OzInformatieobjecttypeId = oz2020 });
        await _context.SaveChangesAsync();
        var service = new ValidatePdfInformatieobjecttypeMappingService(_context, OpenZaakOptions);

        var (isValid, uri) = await service.ValidateAndGetPdfInformatieobjecttypeMapping(DetZaaktype, _versie2020.Id);

        Assert.True(isValid);
        Assert.Equal(new Uri($"{BaseUrl}catalogi/api/v1/informatieobjecttypen/{oz2020}"), uri);
        Assert.False((await service.ValidateAndGetPdfInformatieobjecttypeMapping(DetZaaktype, Guid.NewGuid())).IsValid);
    }
}
