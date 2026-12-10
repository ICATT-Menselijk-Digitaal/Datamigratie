using Datamigratie.Common.Services.OpenZaak;
using Datamigratie.Common.Services.OpenZaak.Models;
using Datamigratie.Common.Services.Selectielijst;
using Datamigratie.Common.Services.Selectielijst.Models;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.Services;
using Moq;

namespace Datamigratie.Tests.Server.Features.MigrateZaken.ManageMigrations.StartMigration.Services;

public class GetSelectielijstGrondslagServiceTests
{
    private const string Catalogi = "https://openzaak.example.com/catalogi/api/v1";
    private const string ProcestypeUrl = "https://selectielijst.openzaak.nl/api/v1/procestypen/6";
    private const string Klasse61Url = "https://selectielijst.openzaak.nl/api/v1/resultaten/61";
    private const string Klasse62Url = "https://selectielijst.openzaak.nl/api/v1/resultaten/62";

    private static readonly Guid VersieId = Guid.Parse("00000000-0000-0000-0000-000000002020");
    private static readonly Guid Resultaattype1Id = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Resultaattype2Id = Guid.Parse("00000000-0000-0000-0000-000000000002");
    private static readonly Guid Resultaattype3Id = Guid.Parse("00000000-0000-0000-0000-000000000003");

    private readonly Mock<IOpenZaakApiClient> _openZaak = new();
    private readonly Mock<ISelectielijstApiClient> _selectielijst = new();

    public GetSelectielijstGrondslagServiceTests()
    {
        SetupZaaktype(ProcestypeUrl);
        _openZaak.Setup(c => c.GetResultaattypenForZaaktype(new Uri($"{Catalogi}/zaaktypen/{VersieId}"))).ReturnsAsync(
        [
            Resultaattype(Resultaattype1Id, Klasse61Url),
            Resultaattype(Resultaattype2Id, Klasse61Url),
            Resultaattype(Resultaattype3Id, Klasse62Url)
        ]);
        _selectielijst.Setup(c => c.GetProcestype(new Uri(ProcestypeUrl), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SelectielijstProcestype { Url = ProcestypeUrl, Nummer = 6, Jaar = 2020, Naam = "Toezicht houden" });
        _selectielijst.Setup(c => c.GetResultaat(new Uri(Klasse61Url), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SelectielijstResultaat { Url = Klasse61Url, ProcesType = ProcestypeUrl, VolledigNummer = "6.1", Naam = "Ingewilligd" });
        _selectielijst.Setup(c => c.GetResultaat(new Uri(Klasse62Url), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SelectielijstResultaat { Url = Klasse62Url, ProcesType = ProcestypeUrl, VolledigNummer = "6.2", Naam = "Geweigerd" });
    }

    private void SetupZaaktype(string? procestypeUrl) =>
        _openZaak.Setup(c => c.GetZaaktype(VersieId)).ReturnsAsync(new OzZaaktype
        {
            Url = $"{Catalogi}/zaaktypen/{VersieId}",
            Identificatie = "ZT-001",
            Omschrijving = "Test zaaktype",
            Catalogus = $"{Catalogi}/catalogussen/{Guid.Empty}",
            SelectielijstProcestype = procestypeUrl,
            Versiedatum = new DateOnly(2020, 1, 1),
            BeginGeldigheid = new DateOnly(2020, 1, 1)
        });

    private static OzResultaattype Resultaattype(Guid id, string klasseUrl) => new()
    {
        Url = $"{Catalogi}/resultaattypen/{id}",
        Omschrijving = $"Resultaattype {id}",
        Selectielijstklasse = klasseUrl
    };

    private static Dictionary<string, Uri> Mappings(params (string DetResultaat, Guid OzResultaattypeId)[] mappings) =>
        mappings.ToDictionary(m => m.DetResultaat, m => new Uri($"{Catalogi}/resultaattypen/{m.OzResultaattypeId}"));

    private GetSelectielijstGrondslagService CreateService() => new(_openZaak.Object, _selectielijst.Object);

    [Fact]
    public async Task GetAsync_ReturnsTheProcestypeNummer_AndTheSelectielijstklassePerDetResultaat()
    {
        var grondslag = await CreateService().GetAsync(VersieId, 2020,
            Mappings(("Ingewilligd", Resultaattype1Id), ("Toegekend", Resultaattype2Id), ("Geweigerd", Resultaattype3Id)));

        Assert.Equal(6, grondslag.ProcestypeNummer);
        Assert.Equal(new Dictionary<string, string> { ["Ingewilligd"] = "6.1", ["Toegekend"] = "6.1", ["Geweigerd"] = "6.2" },
            grondslag.SelectielijstklassePerDetResultaat);
        // a selectielijstklasse shared by two resultaattypen is fetched once
        _selectielijst.Verify(c => c.GetResultaat(new Uri(Klasse61Url), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAsync_Throws_WhenTheVersionDoesNotExist()
    {
        _openZaak.Setup(c => c.GetZaaktype(VersieId)).ReturnsAsync((OzZaaktype?)null);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().GetAsync(VersieId, 2020, Mappings()));

        Assert.Contains(VersieId.ToString(), exception.Message);
        Assert.Contains("selectielijst year 2020", exception.Message);
    }

    [Fact]
    public async Task GetAsync_Throws_WhenAMappedResultaattypeHasNoSelectielijstklasse()
    {
        _openZaak.Setup(c => c.GetResultaattypenForZaaktype(new Uri($"{Catalogi}/zaaktypen/{VersieId}")))
            .ReturnsAsync([Resultaattype(Resultaattype1Id, "")]);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService().GetAsync(VersieId, 2020, Mappings(("Ingewilligd", Resultaattype1Id))));

        Assert.Contains("has no selectielijstklasse", exception.Message);
        Assert.Contains("selectielijst year 2020", exception.Message);
    }

    [Fact]
    public async Task GetAsync_Throws_WhenTheVersionHasNoProcestype()
    {
        SetupZaaktype(null);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().GetAsync(VersieId, 2020, Mappings()));

        Assert.Contains("has no selectielijst procestype", exception.Message);
        Assert.Contains("selectielijst year 2020", exception.Message);
    }

    [Fact]
    public async Task GetAsync_Throws_WhenTheProcestypeIsUnknown()
    {
        _selectielijst.Setup(c => c.GetProcestype(new Uri(ProcestypeUrl), It.IsAny<CancellationToken>())).ReturnsAsync((SelectielijstProcestype?)null);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().GetAsync(VersieId, 2020, Mappings()));

        Assert.Contains(ProcestypeUrl, exception.Message);
    }

    [Fact]
    public async Task GetAsync_Throws_WhenAMappedResultaattypeIsNotPartOfTheVersion()
    {
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService().GetAsync(VersieId, 2020, Mappings(("Ingewilligd", Guid.NewGuid()))));

        Assert.Contains("DET resultaat 'Ingewilligd'", exception.Message);
        Assert.Contains("selectielijst year 2020", exception.Message);
    }

    [Fact]
    public async Task GetAsync_Throws_WhenTheSelectielijstklasseIsUnknown()
    {
        _selectielijst.Setup(c => c.GetResultaat(new Uri(Klasse61Url), It.IsAny<CancellationToken>())).ReturnsAsync((SelectielijstResultaat?)null);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService().GetAsync(VersieId, 2020, Mappings(("Ingewilligd", Resultaattype1Id))));

        Assert.Contains(Klasse61Url, exception.Message);
    }
}
