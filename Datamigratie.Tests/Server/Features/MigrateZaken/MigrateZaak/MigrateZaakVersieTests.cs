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
/// A zaak is migrated with the zaaktype version of the selectielijst year in its selectielijst item.
/// </summary>
public class MigrateZaakVersieTests
{
    private const string Zaaktype2017Url = "https://openzaak.example.com/catalogi/api/v1/zaaktypen/00000000-0000-0000-0000-000000002017";
    private const string Zaaktype2020Url = "https://openzaak.example.com/catalogi/api/v1/zaaktypen/00000000-0000-0000-0000-000000002020";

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
    }

    private MigrateZaakService CreateService(string? selectielijstItemNaam)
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
        Mappers = new()
        {
            ZaakMapper = new("123456789", new Uri(zaaktypeUrl), new()
            {
                { false, ZaakVertrouwelijkheidaanduiding.openbaar },
                { true, ZaakVertrouwelijkheidaanduiding.vertrouwelijk }
            }, new OzZaakKenmerk { Kenmerk = "test", Bron = "Datamigratie" }),
            DocumentMapper = new("123456789", [], [], []),
            BesluitMapper = new("123456789", []),
            PdfMapper = new("123456789", new Uri("https://openzaak.example.com/catalogi/api/v1/informatieobjecttypen/1")),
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
    [InlineData("6.1 2017 Ingewilligd", Zaaktype2017Url)]
    [InlineData("6.1 2020 Ingewilligd", Zaaktype2020Url)]
    public async Task MigrateZaak_CreatesZaak_WithTheVersionOfItsSelectielijstJaar(string selectielijstItemNaam, string expectedZaaktypeUrl)
    {
        await CreateService(selectielijstItemNaam).MigrateZaak("ZAAK-2024-0000001", Versies);

        _openZaak.Verify(c => c.CreateZaak(It.Is<CreateOzZaakRequest>(r => r.Zaaktype == new Uri(expectedZaaktypeUrl))), Times.Once);
    }

    [Fact]
    public async Task MigrateZaak_Fails_NamingItemAndYear_WhenThereIsNoVersionForTheYear()
    {
        var result = await CreateService("6.1 2012 Ingewilligd").MigrateZaak("ZAAK-2024-0000001", Versies);

        Assert.False(result.IsSuccess);
        Assert.Contains("'6.1 2012 Ingewilligd'", result.Message);
        Assert.Contains("selectielijstjaar 2012", result.Message);
        _openZaak.Verify(c => c.CreateZaak(It.IsAny<CreateOzZaakRequest>()), Times.Never);
    }

    [Fact]
    public async Task MigrateZaak_Fails_WhenTheZaakHasNoSelectielijstItem()
    {
        var result = await CreateService(null).MigrateZaak("ZAAK-2024-0000001", Versies);

        Assert.False(result.IsSuccess);
        Assert.Equal("De zaak heeft geen selectielijstitem.", result.Message);
        _openZaak.Verify(c => c.CreateZaak(It.IsAny<CreateOzZaakRequest>()), Times.Never);
    }
}
