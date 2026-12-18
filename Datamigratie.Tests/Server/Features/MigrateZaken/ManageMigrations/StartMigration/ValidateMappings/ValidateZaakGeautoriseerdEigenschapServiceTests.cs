using Datamigratie.Common.Services.OpenZaak;
using Datamigratie.Common.Services.OpenZaak.Models;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.ZaakGeautoriseerd;
using Moq;

namespace Datamigratie.Tests.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings;

public class ValidateZaakGeautoriseerdEigenschapServiceTests
{
    private static readonly Uri ZaaktypeUrl = new("https://openzaak.example.com/catalogi/api/v1/zaaktypen/00000000-0000-0000-0000-000000000001");

    private static ValidateZaakGeautoriseerdEigenschapService CreateService(params string[] eigenschapNamen)
    {
        var client = new Mock<IOpenZaakApiClient>();
        client.Setup(c => c.GetEigenschappenForZaaktype(ZaaktypeUrl))
            .ReturnsAsync([.. eigenschapNamen.Select(naam => new OzEigenschap
            {
                Url = $"https://openzaak.example.com/catalogi/api/v1/eigenschappen/{naam}",
                Naam = naam,
                Zaaktype = ZaaktypeUrl.ToString()
            })]);
        return new ValidateZaakGeautoriseerdEigenschapService(client.Object);
    }

    [Fact]
    public async Task ValidateAndGetEigenschap_ReturnsTheUrl_WhenTheEigenschapExists()
    {
        var (isValid, url) = await CreateService("ANDERE", "ZAAK_GEAUTORISEERD").ValidateAndGetEigenschap(ZaaktypeUrl);

        Assert.True(isValid);
        Assert.Equal(new Uri("https://openzaak.example.com/catalogi/api/v1/eigenschappen/ZAAK_GEAUTORISEERD"), url);
    }

    [Theory]
    [InlineData]
    [InlineData("ANDERE")]
    [InlineData("zaak_geautoriseerd")]
    public async Task ValidateAndGetEigenschap_IsInvalid_WhenTheEigenschapIsMissing(params string[] namen)
    {
        var (isValid, url) = await CreateService(namen).ValidateAndGetEigenschap(ZaaktypeUrl);

        Assert.False(isValid);
        Assert.Null(url);
    }
}
