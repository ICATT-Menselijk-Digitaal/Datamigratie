using Datamigratie.Common.Services.Det;
using Datamigratie.Common.Services.Det.Models;
using Datamigratie.Common.Services.OpenZaak;
using Datamigratie.Common.Services.OpenZaak.Models;
using Datamigratie.Server.Features.MigrateZaken.MigrateZaak;
using Datamigratie.Server.Features.MigrateZaken.MigrateZaak.Models;
using Datamigratie.Server.Features.MigrateZaken.MigrateZaak.Pdf;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Datamigratie.Tests.Server.Features.MigrateZaken.MigrateZaak;

/// <summary>
/// A zaak is migrated with the zaaktype version of the selectielijst year in its selectielijst item,
/// and only when the item matches the procestype and the selectielijstklasse of that version.
/// </summary>
public class MigrateZaakVersieTests
{
    private const string Zaaktype2017Url = "https://openzaak.example.com/catalogi/api/v1/zaaktypen/00000000-0000-0000-0000-000000002017";
    private const string Zaaktype2020Url = "https://openzaak.example.com/catalogi/api/v1/zaaktypen/00000000-0000-0000-0000-000000002020";
    private const string Resultaat = "Ingewilligd";
    private const string PdfInformatieobjecttypeUrl = "https://openzaak.example.com/catalogi/api/v1/informatieobjecttypen/1";

    private readonly Mock<IOpenZaakApiClient> _openZaak = new();

    public MigrateZaakVersieTests()
    {
        _openZaak.Setup(c => c.GetZakenByIdentificatie(It.IsAny<string>())).ReturnsAsync([]);
        _openZaak.Setup(c => c.CreateZaak(It.IsAny<CreateOzZaakRequest>()))
            .ReturnsAsync((CreateOzZaakRequest request) => new OzZaak
            {
                Url = new Uri("https://openzaak.example.com/zaken/api/v1/zaken/zaak-uuid"),
                Zaaktype = request.Zaaktype
            });

        // the zaakgegevens PDF is uploaded for every zaak, so a successful migration needs these
        _openZaak.Setup(c => c.GetInformatieobjecttypenUrlsForZaaktype(It.IsAny<Uri>()))
            .ReturnsAsync([new Uri(PdfInformatieobjecttypeUrl)]);
        _openZaak.Setup(c => c.CreateDocument(It.IsAny<OzDocument>()))
            .ReturnsAsync((OzDocument document) =>
            {
                document.Url = "https://openzaak.example.com/documenten/api/v1/enkelvoudiginformatieobjecten/00000000-0000-0000-0000-000000000001";
                return document;
            });
    }

    private MigrateZaakService CreateService(string? selectielijstItemNaam, string? resultaat = Resultaat)
    {
        var det = new Mock<IDetApiClient>();
        det.Setup(c => c.GetZaakByZaaknummer(It.IsAny<string>())).ReturnsAsync(new DetZaak
        {
            FunctioneleIdentificatie = "ZAAK-2024-0000001",
            Omschrijving = "Test zaak",
            Open = false,
            Startdatum = new DateOnly(2024, 1, 1),
            Streefdatum = new DateOnly(2024, 12, 31),
            CreatieDatumTijd = DateTimeOffset.UtcNow,
            Historie = [],
            Resultaat = resultaat == null ? null : new DetResultaat { Naam = resultaat, Actief = true },
            ArchiveerGegevens = new DetArchiveerGegevens { SelectielijstItemNaam = selectielijstItemNaam }
        });

        return new MigrateZaakService(
            _openZaak.Object,
            det.Object,
            Mock.Of<IZaakgegevensPdfGenerator>(),
            NullLogger<MigrateZaakService>.Instance);
    }

    private static ZaaktypeVersieMappers Versie(int jaar, string zaaktypeUrl) => new()
    {
        SelectielijstJaar = jaar,
        OzZaaktypeVersieId = Guid.NewGuid(),
        ZaakGeautoriseerdEigenschapUrl = new Uri("https://openzaak.example.com/catalogi/api/v1/eigenschappen/zaak-geautoriseerd"),
        Grondslag = new()
        {
            ProcestypeNummer = 6,
            SelectielijstklassePerDetResultaat = new Dictionary<string, string> { [Resultaat] = "6.1" }
        },
        Mappers = new()
        {
            ZaakMapper = new("123456789", new Uri(zaaktypeUrl), new()
            {
                { false, ZaakVertrouwelijkheidaanduiding.openbaar },
                { true, ZaakVertrouwelijkheidaanduiding.vertrouwelijk }
            }, new OzZaakKenmerk { Kenmerk = "test", Bron = "Datamigratie" }),
            DocumentMapper = new("123456789", [], [], []),
            BesluitMapper = new("123456789", []),
            PdfMapper = new("123456789", new Uri(PdfInformatieobjecttypeUrl)),
            ResultaatMapper = new([]),
            StatusMapper = new([]),
            RolMapper = new([])
        }
    };

    private static readonly List<ZaaktypeVersieMappers> Versies =
    [
        Versie(2017, Zaaktype2017Url),
        Versie(2020, Zaaktype2020Url)
    ];

    [Theory]
    [InlineData("6.1 2017 Ingewilligd", 2017, Zaaktype2017Url)]
    [InlineData("6.1 2020 Ingewilligd", 2020, Zaaktype2020Url)]
    public async Task MigrateZaak_CreatesZaak_WithTheVersionOfItsSelectielijstJaar(string selectielijstItemNaam, int jaar, string expectedZaaktypeUrl)
    {
        var result = await CreateService(selectielijstItemNaam).MigrateZaak("ZAAK-2024-0000001", Versies);

        _openZaak.Verify(c => c.CreateZaak(It.Is<CreateOzZaakRequest>(r => r.Zaaktype == new Uri(expectedZaaktypeUrl))), Times.Once);
        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(jaar, result.SelectielijstJaar);
        Assert.Equal(Versies.Single(v => v.SelectielijstJaar == jaar).OzZaaktypeVersieId, result.OzZaaktypeVersieId);
    }

    [Fact]
    public async Task MigrateZaak_Fails_NamingItemAndYear_WhenThereIsNoVersionForTheYear()
    {
        var result = await CreateService("6.1 2012 Ingewilligd").MigrateZaak("ZAAK-2024-0000001", Versies);

        AssertFailedWithoutCreatingZaak(result, "'6.1 2012 Ingewilligd'", "selectielijstjaar 2012");
    }

    [Fact]
    public async Task MigrateZaak_Fails_WhenTheZaakHasNoSelectielijstItem()
    {
        var result = await CreateService(null).MigrateZaak("ZAAK-2024-0000001", Versies);

        AssertFailedWithoutCreatingZaak(result, "De zaak heeft geen selectielijstitem.");
    }

    [Fact]
    public async Task MigrateZaak_Fails_WhenTheDomeinDoesNotMatchTheProcestypeOfTheVersion()
    {
        var result = await CreateService("7.1 2020 Ingewilligd").MigrateZaak("ZAAK-2024-0000001", Versies);

        AssertFailedWithoutCreatingZaak(result, "'7.1 2020 Ingewilligd'", "domein 7", "procestype 6", "selectielijstjaar 2020");
    }

    [Fact]
    public async Task MigrateZaak_Fails_WhenTheZaakHasNoResultaat()
    {
        var result = await CreateService("6.1 2020 Ingewilligd", resultaat: null).MigrateZaak("ZAAK-2024-0000001", Versies);

        AssertFailedWithoutCreatingZaak(result, "'6.1 2020 Ingewilligd'", "geen resultaat");
    }

    [Fact]
    public async Task MigrateZaak_Fails_WhenTheResultaatIsNotMapped()
    {
        var result = await CreateService("6.1 2020 Ingewilligd", resultaat: "Geweigerd").MigrateZaak("ZAAK-2024-0000001", Versies);

        AssertFailedWithoutCreatingZaak(result, "'6.1 2020 Ingewilligd'", "resultaat 'Geweigerd'", "selectielijstjaar 2020");
    }

    [Fact]
    public async Task MigrateZaak_Fails_WhenTheSelectielijstklasseOfTheResultaattypeDoesNotMatchTheItem()
    {
        var result = await CreateService("6.2 2020 Ingewilligd").MigrateZaak("ZAAK-2024-0000001", Versies);

        AssertFailedWithoutCreatingZaak(result, "'6.2 2020 Ingewilligd'", "selectielijstklasse 6.1 in plaats van 6.2", "selectielijstjaar 2020");
    }

    private void AssertFailedWithoutCreatingZaak(MigrateZaakResult result, params string[] expectedInMessage)
    {
        Assert.False(result.IsSuccess);
        foreach (var expected in expectedInMessage)
        {
            Assert.Contains(expected, result.Message);
        }
        Assert.Null(result.SelectielijstJaar);
        Assert.Null(result.OzZaaktypeVersieId);
        _openZaak.Verify(c => c.CreateZaak(It.IsAny<CreateOzZaakRequest>()), Times.Never);
    }
}
