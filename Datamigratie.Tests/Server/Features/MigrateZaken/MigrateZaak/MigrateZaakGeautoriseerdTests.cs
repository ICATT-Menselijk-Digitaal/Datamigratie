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

public class MigrateZaakGeautoriseerdTests
{
    private static readonly Guid ZaakId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Uri ZaakUrl = new($"https://openzaak.example.com/zaken/api/v1/zaken/{ZaakId}");
    private static readonly Uri EigenschapUrl = new("https://openzaak.example.com/catalogi/api/v1/eigenschappen/22222222-2222-2222-2222-222222222222");
    private const string ZaaktypeUrl = "https://openzaak.example.com/catalogi/api/v1/zaaktypen/zaaktype-uuid";
    private const string IotypeUrl = "https://openzaak.example.com/catalogi/api/v1/informatieobjecttypen/iotype-uuid";

    private static Mock<IOpenZaakApiClient> CreateOpenZaakClientMock()
    {
        var mock = new Mock<IOpenZaakApiClient>();
        mock.Setup(c => c.GetZakenByIdentificatie(It.IsAny<string>())).ReturnsAsync([]);
        mock.Setup(c => c.CreateZaak(It.IsAny<CreateOzZaakRequest>()))
            .ReturnsAsync(new OzZaak { Url = ZaakUrl, Zaaktype = new Uri(ZaaktypeUrl) });
        mock.Setup(c => c.CreateDocument(It.IsAny<OzDocument>()))
            .ReturnsAsync(new OzDocument
            {
                Url = "https://openzaak.example.com/documenten/api/v1/enkelvoudiginformatieobjecten/00000000-0000-0000-0000-000000000001",
                Bestandsnaam = "test.pdf",
                Bestandsomvang = 0,
                Inhoud = null,
                Bestandsdelen = [],
                Bronorganisatie = "123456789",
                Creatiedatum = DateOnly.FromDateTime(DateTime.Today),
                Titel = "Test",
                Vertrouwelijkheidaanduiding = DocumentVertrouwelijkheidaanduiding.openbaar,
                Auteur = "test",
                Status = DocumentStatus.definitief,
                Taal = "nld",
                Link = "",
                Beschrijving = "",
                Verschijningsvorm = "",
                Informatieobjecttype = new Uri(IotypeUrl),
                Trefwoorden = []
            });
        return mock;
    }

    private static MigrateZaakService CreateService(Mock<IOpenZaakApiClient> openZaakClientMock, DetZaak zaak)
    {
        var detClientMock = new Mock<IDetApiClient>();
        detClientMock.Setup(c => c.GetZaakByZaaknummer(It.IsAny<string>())).ReturnsAsync(zaak);

        return new MigrateZaakService(
            openZaakClientMock.Object,
            detClientMock.Object,
            Mock.Of<IZaakgegevensPdfGenerator>(),
            NullLogger<MigrateZaakService>.Instance);
    }

    private static List<ZaaktypeVersieMappers> CreateMapping() =>
    [
        new ZaaktypeVersieMappers
        {
            SelectielijstJaar = 2020,
            OzZaaktypeVersieId = Guid.Empty,
            ZaakGeautoriseerdEigenschapUrl = EigenschapUrl,
            Grondslag = new()
            {
                ProcestypeNummer = 6,
                SelectielijstklassePerDetResultaat = new Dictionary<string, string> { ["Ingewilligd"] = "6.1" }
            },
            Mappers = new()
            {
                DocumentMapper = new("123456789", [], [], []),
                ZaakMapper = new("123456789", new Uri("https://example.com"), new()
                {
                    { false, ZaakVertrouwelijkheidaanduiding.openbaar },
                    { true, ZaakVertrouwelijkheidaanduiding.vertrouwelijk }
                }, new OzZaakKenmerk { Kenmerk = "test", Bron = "Datamigratie" }),
                BesluitMapper = new("123456789", []),
                PdfMapper = new("123456789", new Uri(IotypeUrl)),
                ResultaatMapper = new([]),
                StatusMapper = new([]),
                RolMapper = new([])
            }
        }
    ];

    private static DetZaak CreateDetZaak(bool geautoriseerd, List<string>? medewerkers) =>
        new()
        {
            FunctioneleIdentificatie = "ZAAK-2024-0000001",
            Omschrijving = "Test zaak",
            Open = false,
            Startdatum = new DateOnly(2024, 1, 1),
            Streefdatum = new DateOnly(2024, 12, 31),
            CreatieDatumTijd = DateTimeOffset.UtcNow,
            Historie = [],
            Resultaat = new DetResultaat { Naam = "Ingewilligd", Actief = true },
            ArchiveerGegevens = new DetArchiveerGegevens { SelectielijstItemNaam = "6.1 2020 Ingewilligd" },
            GeautoriseerdVoorMedewerkers = geautoriseerd,
            GeautoriseerdeMedewerkers = medewerkers
        };

    [Fact]
    public async Task MigrateZaak_WithFlagSet_CreatesTheZaakeigenschapOnce_AndReturnsTheUsernames()
    {
        var clientMock = CreateOpenZaakClientMock();
        var service = CreateService(clientMock, CreateDetZaak(true, ["jan", "piet"]));

        var result = await service.MigrateZaak("zaak-123", CreateMapping());

        Assert.True(result.IsSuccess);
        clientMock.Verify(c => c.CreateZaakeigenschap(
            ZaakId,
            It.Is<CreateOzZaakeigenschapRequest>(r =>
                r.Zaak == ZaakUrl &&
                r.Eigenschap == EigenschapUrl &&
                r.Waarde == ZaakGeautoriseerd.Waarde),
            It.IsAny<CancellationToken>()),
            Times.Once);
        Assert.True(result.GeautoriseerdVoorMedewerkers);
        Assert.Equal(["jan", "piet"], result.GeautoriseerdeMedewerkers);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MigrateZaak_WithFlagSetAndNoUsernames_StillCreatesTheZaakeigenschap(bool emptyList)
    {
        var clientMock = CreateOpenZaakClientMock();
        var service = CreateService(clientMock, CreateDetZaak(true, emptyList ? [] : null));

        var result = await service.MigrateZaak("zaak-123", CreateMapping());

        Assert.True(result.IsSuccess);
        clientMock.Verify(c => c.CreateZaakeigenschap(It.IsAny<Guid>(), It.IsAny<CreateOzZaakeigenschapRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.True(result.GeautoriseerdVoorMedewerkers);
        Assert.Empty(result.GeautoriseerdeMedewerkers);
    }

    [Fact]
    public async Task MigrateZaak_WithFlagNotSetButUsernames_DoesNotCreateTheZaakeigenschap()
    {
        var clientMock = CreateOpenZaakClientMock();
        var service = CreateService(clientMock, CreateDetZaak(false, ["jan"]));

        var result = await service.MigrateZaak("zaak-123", CreateMapping());

        Assert.True(result.IsSuccess);
        clientMock.Verify(c => c.CreateZaakeigenschap(It.IsAny<Guid>(), It.IsAny<CreateOzZaakeigenschapRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.False(result.GeautoriseerdVoorMedewerkers);
    }

    [Fact]
    public async Task MigrateZaak_WhenCreatingTheZaakeigenschapFails_FailsTheZaak()
    {
        var clientMock = CreateOpenZaakClientMock();
        clientMock.Setup(c => c.CreateZaakeigenschap(It.IsAny<Guid>(), It.IsAny<CreateOzZaakeigenschapRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("boom"));
        var service = CreateService(clientMock, CreateDetZaak(true, ["jan"]));

        var result = await service.MigrateZaak("zaak-123", CreateMapping());

        Assert.False(result.IsSuccess);
    }
}
