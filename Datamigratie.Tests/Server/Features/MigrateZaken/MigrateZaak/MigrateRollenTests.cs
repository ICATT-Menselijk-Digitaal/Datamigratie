using System.Collections.Concurrent;
using System.Diagnostics;
using Datamigratie.Common.Config;
using Datamigratie.Common.Services.Det;
using Datamigratie.Common.Services.Det.Models;
using Datamigratie.Common.Services.OpenZaak;
using Datamigratie.Common.Services.OpenZaak.Models;
using Datamigratie.Server.Features.MigrateZaken;
using Datamigratie.Server.Features.MigrateZaken.MigrateZaak;
using Datamigratie.Server.Features.MigrateZaken.MigrateZaak.Models;
using Datamigratie.Server.Features.MigrateZaken.MigrateZaak.Pdf;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace Datamigratie.Tests.Server.Features.MigrateZaken.MigrateZaak;

public class MigrateRollenTests
{
    private const string BehandelaarRoltypeUrl = "https://openzaak.example.com/catalogi/api/v1/roltypen/behandelaar-uuid";
    private const string ZaakUrl = "https://openzaak.example.com/zaken/api/v1/zaken/zaak-uuid";
    private const string ZaaktypeUrl = "https://openzaak.example.com/catalogi/api/v1/zaaktypen/zaaktype-uuid";
    private const string IotypeUrl = "https://openzaak.example.com/catalogi/api/v1/informatieobjecttypen/iotype-uuid";

    private static MigrateZaakService CreateService(Mock<IOpenZaakApiClient> openZaakClientMock, DetZaak? zaak = null)
    {
        var detClientMock = new Mock<IDetApiClient>();
        detClientMock.Setup(c => c.GetZaakByZaaknummer(It.IsAny<string>()))
            .ReturnsAsync(zaak ?? CreateDetZaak());
        var pdfGeneratorMock = new Mock<IZaakgegevensPdfGenerator>();
        pdfGeneratorMock.Setup(g => g.GenerateZaakgegevensPdf(It.IsAny<DetZaak>(), It.IsAny<Stream>()));

        return new MigrateZaakService(
            openZaakClientMock.Object,
            detClientMock.Object,
            pdfGeneratorMock.Object,
            NullLogger<MigrateZaakService>.Instance);
    }

    private static Mock<IOpenZaakApiClient> CreateOpenZaakClientMock()
    {
        var mock = new Mock<IOpenZaakApiClient>();

        mock.Setup(c => c.GetZakenByIdentificatie(It.IsAny<string>()))
            .ReturnsAsync([]);

        mock.Setup(c => c.CreateZaak(It.IsAny<CreateOzZaakRequest>()))
            .ReturnsAsync(new OzZaak
            {
                Url = new Uri(ZaakUrl),
                Zaaktype = new Uri(ZaaktypeUrl)
            });

        mock.Setup(c => c.GetInformatieobjecttypenUrlsForZaaktype(It.IsAny<Uri>()))
            .ReturnsAsync([new Uri(IotypeUrl)]);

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

        mock.Setup(c => c.KoppelDocument(It.IsAny<OzZaak>(), It.IsAny<OzDocument>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        mock.Setup(c => c.UploadBestand(It.IsAny<OzDocument>(), It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        mock.Setup(c => c.UnlockDocument(It.IsAny<Guid>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        mock.Setup(c => c.CreateRol(It.IsAny<OzCreateRolRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        return mock;
    }

    private static List<ZaaktypeVersieMappers> CreateMapping(Dictionary<DetRolType, Uri>? roltypeMappings = null, string rsin = "123456789") =>
    [
        new ZaaktypeVersieMappers
        {
            SelectielijstJaar = 2020,
            OzZaaktypeVersieId = Guid.Empty,
            ZaakGeautoriseerdEigenschapUrl = new Uri("https://openzaak.example.com/catalogi/api/v1/eigenschappen/zaak-geautoriseerd"),
            Grondslag = new()
            {
                ProcestypeNummer = 6,
                SelectielijstklassePerDetResultaat = new Dictionary<string, string> { ["Ingewilligd"] = "6.1" }
            },
            Mappers = new()
            {
                DocumentMapper = new(rsin, [], [], []),
                ZaakMapper = new(rsin, new Uri("https://example.com"), new()
                {
                    { false, ZaakVertrouwelijkheidaanduiding.openbaar },
                    { true, ZaakVertrouwelijkheidaanduiding.vertrouwelijk }
                }, new OzZaakKenmerk { Kenmerk = "test", Bron = "Datamigratie" }),
                BesluitMapper = new(rsin, []),
                PdfMapper = new(rsin, new Uri("https://example.com")),
                ResultaatMapper = new([]),
                StatusMapper = new([]),
                RolMapper = new(roltypeMappings ?? new()
                {
                    { DetRolType.behandelaar, new Uri(BehandelaarRoltypeUrl) }
                })
            }
        }
    ];

    private static DetZaak CreateDetZaak(string? behandelaar = "medewerker-123") =>
        new()
        {
            FunctioneleIdentificatie = "ZAAK-2024-0000001",
            Omschrijving = "Test zaak",
            Open = false,
            Behandelaar = behandelaar,
            Startdatum = new DateOnly(2024, 1, 1),
            Streefdatum = new DateOnly(2024, 12, 31),
            CreatieDatumTijd = DateTimeOffset.UtcNow,
            Historie = [],
            Resultaat = new DetResultaat { Naam = "Ingewilligd", Actief = true },
            ArchiveerGegevens = new DetArchiveerGegevens { SelectielijstItemNaam = "6.1 2020 Ingewilligd" }
        };

    [Fact]
    public async Task MigrateZaak_WithBehandelaarAndRoltype_CreatesRolInOpenZaak()
    {
        var clientMock = CreateOpenZaakClientMock();
        var service = CreateService(clientMock, CreateDetZaak("medewerker-123"));

        await service.MigrateZaak("zaak-123", CreateMapping());

        clientMock.Verify(c => c.CreateRol(
            It.Is<OzCreateRolRequest>(r =>
                r.BetrokkeneType == BetrokkeneType.medewerker &&
                r.Roltype == new Uri(BehandelaarRoltypeUrl) &&
                r.BetrokkeneIdentificatie.Identificatie == "medewerker-123" &&
                r.Zaak == new Uri(ZaakUrl)),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task MigrateZaak_WithoutBehandelaar_DoesNotCreateRol()
    {
        var clientMock = CreateOpenZaakClientMock();
        var service = CreateService(clientMock, CreateDetZaak(behandelaar: null));

        await service.MigrateZaak("zaak-123", CreateMapping());

        clientMock.Verify(c => c.CreateRol(It.IsAny<OzCreateRolRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task MigrateZaak_WhenRoltypeIsAlleenPdf_DoesNotCreateRol()
    {
        var clientMock = CreateOpenZaakClientMock();
        var service = CreateService(clientMock, CreateDetZaak("medewerker-123"));

        // Alleen-PDF rollen are excluded from the dictionary by ValidateRoltypeMappingsService
        var mapping = CreateMapping([]);

        await service.MigrateZaak("zaak-123", mapping);

        clientMock.Verify(c => c.CreateRol(It.IsAny<OzCreateRolRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task MigrateZaak_WhenNoBehandelaarMapping_DoesNotCreateRol()
    {
        var clientMock = CreateOpenZaakClientMock();
        var service = CreateService(clientMock, CreateDetZaak("medewerker-123"));

        var mapping = CreateMapping([]);

        await service.MigrateZaak("zaak-123", mapping);

        clientMock.Verify(c => c.CreateRol(It.IsAny<OzCreateRolRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task MigrateZaak_WithUnknownRolKey_DoesNotCreateRol()
    {
        var clientMock = CreateOpenZaakClientMock();
        var service = CreateService(clientMock, CreateDetZaak("medewerker-123"));

        var mapping = CreateMapping(new Dictionary<DetRolType, Uri>
        {
            { DetRolType.initiator, new Uri("https://openzaak.example.com/catalogi/api/v1/roltypen/initiator-uuid") }
        });

        await service.MigrateZaak("zaak-123", mapping);

        clientMock.Verify(c => c.CreateRol(It.IsAny<OzCreateRolRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task MigrateZaak_WithBetrokkenePersoon_CreatesNatuurlijkPersoonRol()
    {
        var zaak = CreateDetZaak();
        zaak.Betrokkenen =
        [
            new DetBetrokkene
            {
                IndCorrespondentie = false,
                TypeBetrokkenheid = DetRolType.belanghebbende,
                Betrokkene = CreateDetPersoon("123456789")
            }
        ];
        var clientMock = CreateOpenZaakClientMock();
        var service = CreateService(clientMock, zaak);

        const string belanghebbendeRoltypeUrl = "https://openzaak.example.com/catalogi/api/v1/roltypen/belanghebbende-uuid";
        var mapping = CreateMapping(new Dictionary<DetRolType, Uri>
        {
            { DetRolType.behandelaar, new Uri(BehandelaarRoltypeUrl) },
            { DetRolType.belanghebbende, new Uri(belanghebbendeRoltypeUrl) }
        });



        await service.MigrateZaak("zaak-123", mapping);

        clientMock.Verify(c => c.CreateRol(
            It.Is<OzCreateRolRequest>(r =>
                r.BetrokkeneType == BetrokkeneType.natuurlijk_persoon &&
                r.Roltype == new Uri(belanghebbendeRoltypeUrl) &&
                r.BetrokkeneIdentificatie.InpBsn == "123456789" &&
                r.IndicatieMachtiging == null &&
                r.Zaak == new Uri(ZaakUrl)),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task MigrateZaak_WithBetrokkeneBedrijf_CreatesNietNatuurlijkPersoonRol()
    {

        const string melderRoltypeUrl = "https://openzaak.example.com/catalogi/api/v1/roltypen/melder-uuid";
        var mapping = CreateMapping(new Dictionary<DetRolType, Uri>
        {
            { DetRolType.behandelaar, new Uri(BehandelaarRoltypeUrl) },
            { DetRolType.melder, new Uri(melderRoltypeUrl) }
        });

        var zaak = CreateDetZaak();
        zaak.Betrokkenen =
        [
            new DetBetrokkene
            {
                IndCorrespondentie = false,
                TypeBetrokkenheid = DetRolType.melder,
                Betrokkene = CreateDetBedrijf("12345678", "000012345678")
            }
        ];

        var clientMock = CreateOpenZaakClientMock();
        var service = CreateService(clientMock, zaak);

        await service.MigrateZaak("zaak-123", mapping);

        clientMock.Verify(c => c.CreateRol(
            It.Is<OzCreateRolRequest>(r =>
                r.BetrokkeneType == BetrokkeneType.niet_natuurlijk_persoon &&
                r.Roltype == new Uri(melderRoltypeUrl) &&
                r.BetrokkeneIdentificatie.KvkNummer == "12345678" &&
                r.BetrokkeneIdentificatie.VestigingsNummer == "000012345678" &&
                r.IndicatieMachtiging == null &&
                r.Zaak == new Uri(ZaakUrl)),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task MigrateZaak_WithGemachtigde_SetsIndicatieMachtiging()
    {
        const string gemachtigdeRoltypeUrl = "https://openzaak.example.com/catalogi/api/v1/roltypen/gemachtigde-uuid";
        var mapping = CreateMapping(new Dictionary<DetRolType, Uri>
        {
            { DetRolType.behandelaar, new Uri(BehandelaarRoltypeUrl) },
            { DetRolType.gemachtigde, new Uri(gemachtigdeRoltypeUrl) }
        });

        var zaak = CreateDetZaak();
        zaak.Betrokkenen =
        [
            new DetBetrokkene
            {
                IndCorrespondentie = false,
                TypeBetrokkenheid = DetRolType.gemachtigde,
                Betrokkene = CreateDetPersoon("987654321")
            }
        ];

        var clientMock = CreateOpenZaakClientMock();
        var service = CreateService(clientMock, zaak);

        await service.MigrateZaak("zaak-123", mapping);

        clientMock.Verify(c => c.CreateRol(
            It.Is<OzCreateRolRequest>(r =>
                r.BetrokkeneType == BetrokkeneType.natuurlijk_persoon &&
                r.Roltype == new Uri(gemachtigdeRoltypeUrl) &&
                r.BetrokkeneIdentificatie.InpBsn == "987654321" &&
                r.IndicatieMachtiging == "gemachtigde" &&
                r.Zaak == new Uri(ZaakUrl)),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task MigrateZaak_WithBetrokkeneAlleenPdf_DoesNotCreateRol()
    {
        // Initiator is alleen-PDF: absent from the dictionary
        var mapping = CreateMapping(new Dictionary<DetRolType, Uri>
        {
            { DetRolType.behandelaar, new Uri(BehandelaarRoltypeUrl) }
        });

        var zaak = CreateDetZaak(behandelaar: null);
        zaak.Betrokkenen =
        [
            new DetBetrokkene
            {
                IndCorrespondentie = false,
                TypeBetrokkenheid = DetRolType.initiator,
                Betrokkene = CreateDetPersoon("111222333")
            }
        ];

        var clientMock = CreateOpenZaakClientMock();
        var service = CreateService(clientMock, zaak);

        await service.MigrateZaak("zaak-123", mapping);

        clientMock.Verify(c => c.CreateRol(It.IsAny<OzCreateRolRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task MigrateZaak_WithBetrokkeneUnknownSubjecttype_SkipsBetrokkene()
    {
        const string melderRoltypeUrl = "https://openzaak.example.com/catalogi/api/v1/roltypen/melder-uuid";
        var mapping = CreateMapping(new Dictionary<DetRolType, Uri>
        {
            { DetRolType.behandelaar, new Uri(BehandelaarRoltypeUrl) },
            { DetRolType.melder, new Uri(melderRoltypeUrl) }
        });

        var zaak = CreateDetZaak(behandelaar: null);
        zaak.Betrokkenen =
        [
            new DetBetrokkene
            {
                IndCorrespondentie = false,
                TypeBetrokkenheid = DetRolType.melder,
                Betrokkene = CreateDetPersoon()
            }
        ];

        var clientMock = CreateOpenZaakClientMock();
        var service = CreateService(clientMock, zaak);

        await service.MigrateZaak("zaak-123", mapping);

        clientMock.Verify(c => c.CreateRol(It.IsAny<OzCreateRolRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task MigrateZaak_WithPersoonMissingBsn_SkipsBetrokkene()
    {
        const string belanghebbendeRoltypeUrl = "https://openzaak.example.com/catalogi/api/v1/roltypen/belanghebbende-uuid";
        var mapping = CreateMapping(new Dictionary<DetRolType, Uri>
        {
            { DetRolType.behandelaar, new Uri(BehandelaarRoltypeUrl) },
            { DetRolType.belanghebbende, new Uri(belanghebbendeRoltypeUrl) }
        });

        var zaak = CreateDetZaak(behandelaar: null);
        zaak.Betrokkenen =
        [
            new DetBetrokkene
            {
                IndCorrespondentie = false,
                TypeBetrokkenheid = DetRolType.belanghebbende,
                Betrokkene = CreateDetPersoon()
            }
        ];

        var clientMock = CreateOpenZaakClientMock();
        var service = CreateService(clientMock, zaak);

        await service.MigrateZaak("zaak-123", mapping);

        clientMock.Verify(c => c.CreateRol(It.IsAny<OzCreateRolRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task MigrateZaak_WithBedrijfMissingKvkNummer_SkipsBetrokkene()
    {
        const string melderRoltypeUrl = "https://openzaak.example.com/catalogi/api/v1/roltypen/melder-uuid";
        var mapping = CreateMapping(new Dictionary<DetRolType, Uri>
        {
            { DetRolType.behandelaar, new Uri(BehandelaarRoltypeUrl) },
            { DetRolType.melder, new Uri(melderRoltypeUrl) }
        });

        var zaak = CreateDetZaak(behandelaar: null);
        zaak.Betrokkenen =
        [
            new DetBetrokkene
            {
                IndCorrespondentie = false,
                TypeBetrokkenheid = DetRolType.melder,
                Betrokkene = CreateDetBedrijf()
            }
        ];

        var clientMock = CreateOpenZaakClientMock();
        var service = CreateService(clientMock, zaak);

        await service.MigrateZaak("zaak-123", mapping);

        clientMock.Verify(c => c.CreateRol(It.IsAny<OzCreateRolRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private const string InitiatorRoltypeUrl = "https://openzaak.example.com/catalogi/api/v1/roltypen/initiator-uuid";

    [Fact]
    public async Task MigrateZaak_WithInitiatorPersoon_CreatesNatuurlijkPersoonRol()
    {
        var mapping = CreateMapping(new Dictionary<DetRolType, Uri>
        {
            { DetRolType.initiator, new Uri(InitiatorRoltypeUrl) }
        });

        var zaak = CreateDetZaak(behandelaar: null);
        zaak.Initiator = CreateDetPersoon("123456789");

        var clientMock = CreateOpenZaakClientMock();
        var service = CreateService(clientMock, zaak);

        await service.MigrateZaak("zaak-123", mapping);

        clientMock.Verify(c => c.CreateRol(
            It.Is<OzCreateRolRequest>(r =>
                r.BetrokkeneType == BetrokkeneType.natuurlijk_persoon &&
                r.Roltype == new Uri(InitiatorRoltypeUrl) &&
                r.BetrokkeneIdentificatie.InpBsn == "123456789" &&
                r.Zaak == new Uri(ZaakUrl)),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task MigrateZaak_WithInitiatorBedrijf_CreatesNietNatuurlijkPersoonRol()
    {
        var mapping = CreateMapping(new Dictionary<DetRolType, Uri>
        {
            { DetRolType.initiator, new Uri(InitiatorRoltypeUrl) }
        });

        var zaak = CreateDetZaak(behandelaar: null);
        zaak.Initiator = CreateDetBedrijf("87654321", "000087654321");

        var clientMock = CreateOpenZaakClientMock();
        var service = CreateService(clientMock, zaak);

        await service.MigrateZaak("zaak-123", mapping);

        clientMock.Verify(c => c.CreateRol(
            It.Is<OzCreateRolRequest>(r =>
                r.BetrokkeneType == BetrokkeneType.niet_natuurlijk_persoon &&
                r.Roltype == new Uri(InitiatorRoltypeUrl) &&
                r.BetrokkeneIdentificatie.KvkNummer == "87654321" &&
                r.BetrokkeneIdentificatie.VestigingsNummer == "000087654321" &&
                r.Zaak == new Uri(ZaakUrl)),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task MigrateZaak_WithInitiatorNull_DoesNotCreateInitiatorRol()
    {
        var mapping = CreateMapping(new Dictionary<DetRolType, Uri>
        {
            { DetRolType.initiator, new Uri(InitiatorRoltypeUrl) }
        });

        var zaak = CreateDetZaak(behandelaar: null);
        zaak.Initiator = null;

        var clientMock = CreateOpenZaakClientMock();
        var service = CreateService(clientMock, zaak);

        await service.MigrateZaak("zaak-123", mapping);

        clientMock.Verify(c => c.CreateRol(It.IsAny<OzCreateRolRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task MigrateZaak_WithInitiatorPersoonMissingBsn_SkipsInitiator()
    {
        var mapping = CreateMapping(new Dictionary<DetRolType, Uri>
        {
            { DetRolType.initiator, new Uri(InitiatorRoltypeUrl) }
        });

        var zaak = CreateDetZaak(behandelaar: null);
        zaak.Initiator = CreateDetPersoon();

        var clientMock = CreateOpenZaakClientMock();
        var service = CreateService(clientMock, zaak);

        await service.MigrateZaak("zaak-123", mapping);

        clientMock.Verify(c => c.CreateRol(It.IsAny<OzCreateRolRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task MigrateZaak_WithInitiatorBedrijfMissingKvkNummer_SkipsInitiator()
    {
        var mapping = CreateMapping(new Dictionary<DetRolType, Uri>
        {
            { DetRolType.initiator, new Uri(InitiatorRoltypeUrl) }
        });

        var zaak = CreateDetZaak(behandelaar: null);
        zaak.Initiator = CreateDetBedrijf();

        var clientMock = CreateOpenZaakClientMock();
        var service = CreateService(clientMock, zaak);

        await service.MigrateZaak("zaak-123", mapping);

        clientMock.Verify(c => c.CreateRol(It.IsAny<OzCreateRolRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task MigrateZaak_WithNoInitiatorMapping_DoesNotCreateInitiatorRol()
    {
        // No "Initiator" key in mappings
        var mapping = CreateMapping(new Dictionary<DetRolType, Uri>
        {
            { DetRolType.behandelaar, new Uri(BehandelaarRoltypeUrl) }
        });

        var zaak = CreateDetZaak(behandelaar: null);
        zaak.Initiator = CreateDetPersoon("123456789");

        var clientMock = CreateOpenZaakClientMock();
        var service = CreateService(clientMock, zaak);

        await service.MigrateZaak("zaak-123", mapping);

        clientMock.Verify(c => c.CreateRol(It.IsAny<OzCreateRolRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task MigrateZaak_WhenStepThrows_MarksStepSpanAsFailed()
    {
        var spans = new ConcurrentBag<Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == MigrationTelemetry.Name,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = spans.Add
        };
        ActivitySource.AddActivityListener(listener);

        var clientMock = CreateOpenZaakClientMock();
        clientMock.Setup(c => c.CreateRol(It.IsAny<OzCreateRolRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("rol failed"));
        var service = CreateService(clientMock);

        await service.MigrateZaak("zaak-step-failure", CreateMapping());

        // other tests run in parallel, so only look at the spans in the trace of this zaak
        var zaakSpan = spans.Single(s => Equals(s.GetTagItem("zaak.identificatie"), "zaak-step-failure"));
        var stepSpans = spans.Where(s => s.TraceId == zaakSpan.TraceId).ToList();
        Assert.Equal(ActivityStatusCode.Error, stepSpans.Single(s => s.OperationName == "MigrateRollen").Status);
        Assert.Equal(ActivityStatusCode.Unset, stepSpans.Single(s => s.OperationName == "CreateZaak").Status);
    }

    private static DetPersoon CreateDetPersoon(string? bsn = null) =>
        new()
        {
            HandmatigToegevoegd = false,
            Geblokkeerd = false,
            CurateleRegister = false,
            InOnderzoek = false,
            BeperkingVerstrekking = false,
            AfnemerIndicatie = false,
            BurgerServiceNummer = bsn
        };

    private static DetBedrijf CreateDetBedrijf(string? kvkNummer = null, string? vestigingsnummer = null) =>
        new()
        {
            HandmatigToegevoegd = false,
            InSurceance = false,
            Failliet = false,
            Ingangsdatum = new DateOnly(2024, 1, 1),
            Vestigingstype = "hoofd",
            KvkNummer = kvkNummer,
            Vestigingsnummer = vestigingsnummer
        };

    [Fact]
    public async Task MigrateZaak_WithMultipleExistingZaken_DeletesAllBeforeCreating()
    {
        var zaakUrl1 = new Uri("https://openzaak.example.com/zaken/api/v1/zaken/aaaaaaaa-0000-0000-0000-000000000001");
        var zaakUrl2 = new Uri("https://openzaak.example.com/zaken/api/v1/zaken/bbbbbbbb-0000-0000-0000-000000000002");
        var zaakId1 = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
        var zaakId2 = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");

        var clientMock = CreateOpenZaakClientMock();
        clientMock.Setup(c => c.GetZakenByIdentificatie(It.IsAny<string>()))
            .ReturnsAsync([
                new OzZaak { Url = zaakUrl1, Zaaktype = new Uri(ZaaktypeUrl), Kenmerken = [new OzZaakKenmerk { Kenmerk = "test", Bron = "Datamigratie" }] },
                new OzZaak { Url = zaakUrl2, Zaaktype = new Uri(ZaaktypeUrl), Kenmerken = [new OzZaakKenmerk { Kenmerk = "test", Bron = "Datamigratie" }] }
            ]);
        clientMock.Setup(c => c.GetZaakInformatieobjectenForZaak(It.IsAny<Uri>()))
            .ReturnsAsync([]);
        clientMock.Setup(c => c.GetBesluitenForZaak(It.IsAny<Uri>()))
            .ReturnsAsync([]);
        clientMock.Setup(c => c.DeleteZaak(It.IsAny<Guid>()))
            .Returns(Task.CompletedTask);

        var service = CreateService(clientMock);

        await service.MigrateZaak("zaak-123", CreateMapping());

        clientMock.Verify(c => c.DeleteZaak(zaakId1), Times.Once);
        clientMock.Verify(c => c.DeleteZaak(zaakId2), Times.Once);
        clientMock.Verify(c => c.CreateZaak(It.IsAny<CreateOzZaakRequest>()), Times.Once);
    }
}
