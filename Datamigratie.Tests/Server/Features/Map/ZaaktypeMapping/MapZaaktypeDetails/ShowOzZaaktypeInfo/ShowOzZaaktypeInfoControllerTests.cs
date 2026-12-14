using Datamigratie.Common.Services.OpenZaak;
using Datamigratie.Common.Services.OpenZaak.Models;
using Datamigratie.Common.Services.Selectielijst;
using Datamigratie.Common.Services.Selectielijst.Models;
using Datamigratie.Server.Features.Map.ZaaktypeMapping.MapZaaktypeDetails.ShowOzZaaktypeInfo;
using Datamigratie.Server.Features.Map.ZaaktypeMapping.MapZaaktypeDetails.ShowOzZaaktypeInfo.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Datamigratie.Tests.Server.Features.Map.ZaaktypeMapping.MapZaaktypeDetails.ShowOzZaaktypeInfo;

public class ShowOzZaaktypeInfoControllerTests
{
    private const string Procestype2017 = "https://selectielijst.example.com/api/v1/procestypen/2017-6";

    private readonly Mock<IOpenZaakApiClient> _openZaak = new();
    private readonly Mock<ISelectielijstApiClient> _selectielijst = new();

    private readonly OzZaaktype _versie = new()
    {
        Url = $"https://openzaak.example.com/catalogi/api/v1/zaaktypen/{Guid.NewGuid()}",
        Identificatie = "ZT-001",
        Omschrijving = "Test zaaktype",
        Catalogus = $"https://openzaak.example.com/catalogi/api/v1/catalogussen/{Guid.NewGuid()}",
        SelectielijstProcestype = Procestype2017,
        Versiedatum = new DateOnly(2018, 1, 1),
        BeginGeldigheid = new DateOnly(2018, 1, 2),
        EindeGeldigheid = new DateOnly(2020, 12, 31)
    };

    public ShowOzZaaktypeInfoControllerTests()
    {
        _openZaak.Setup(c => c.GetZaaktype(It.IsAny<Guid>())).ReturnsAsync(_versie);
        _openZaak.Setup(c => c.GetStatustypesForZaaktype(It.IsAny<Uri>())).ReturnsAsync([]);
        _openZaak.Setup(c => c.GetResultaattypenForZaaktype(It.IsAny<Uri>())).ReturnsAsync([]);
        _openZaak.Setup(c => c.GetInformatieobjecttypenForZaaktype(It.IsAny<Uri>())).ReturnsAsync([]);
        _openZaak.Setup(c => c.GetBesluittypenForZaaktype(It.IsAny<Uri>())).ReturnsAsync([]);
        _openZaak.Setup(c => c.GetRoltypesForZaaktype(It.IsAny<Uri>())).ReturnsAsync([]);
    }

    private async Task<EnrichedOzZaaktype> GetZaaktype()
    {
        var controller = new ShowOzZaaktypeInfoController(
            _openZaak.Object,
            _selectielijst.Object,
            NullLogger<ShowOzZaaktypeInfoController>.Instance);
        var result = await controller.GetZaaktype(Guid.NewGuid());
        return Assert.IsType<EnrichedOzZaaktype>(result.Value);
    }

    [Fact]
    public async Task GetZaaktype_ReturnsVersionDetailsAndSelectielijstProcestype()
    {
        _selectielijst.Setup(c => c.GetProcestype(new Uri(Procestype2017), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SelectielijstProcestype { Url = Procestype2017, Nummer = 6, Naam = "Verzoeken behandelen", Jaar = 2017 });

        var zaaktype = await GetZaaktype();

        Assert.Equal(new DateOnly(2018, 1, 1), zaaktype.Versiedatum);
        Assert.Equal(new DateOnly(2018, 1, 2), zaaktype.BeginGeldigheid);
        Assert.Equal(new DateOnly(2020, 12, 31), zaaktype.EindeGeldigheid);
        Assert.NotNull(zaaktype.SelectielijstProcestype);
        Assert.Equal(6, zaaktype.SelectielijstProcestype.Nummer);
        Assert.Equal("Verzoeken behandelen", zaaktype.SelectielijstProcestype.Naam);
        Assert.Equal(2017, zaaktype.SelectielijstProcestype.Jaar);
    }

    [Fact]
    public async Task GetZaaktype_ReturnsNoProcestype_WhenSelectielijstApiCantBeReached()
    {
        _selectielijst.Setup(c => c.GetProcestype(It.IsAny<Uri>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("unreachable"));

        var zaaktype = await GetZaaktype();

        Assert.Null(zaaktype.SelectielijstProcestype);
        Assert.Equal("ZT-001", zaaktype.Identificatie);
    }

    [Fact]
    public async Task GetZaaktype_ReturnsNoProcestype_WhenVersionHasNone()
    {
        _versie.SelectielijstProcestype = null;

        var zaaktype = await GetZaaktype();

        Assert.Null(zaaktype.SelectielijstProcestype);
        _selectielijst.VerifyNoOtherCalls();
    }
}
