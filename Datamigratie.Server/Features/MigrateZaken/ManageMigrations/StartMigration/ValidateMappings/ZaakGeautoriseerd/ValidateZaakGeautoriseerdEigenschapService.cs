using Datamigratie.Common.Services.OpenZaak;

namespace Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.ZaakGeautoriseerd;

public interface IValidateZaakGeautoriseerdEigenschapService
{
    /// <summary>
    /// Checks that the OZ zaaktype has the eigenschap <see cref="MigrateZaak.ZaakGeautoriseerd.EigenschapNaam"/>.
    /// </summary>
    Task<(bool IsValid, Uri? EigenschapUrl)> ValidateAndGetEigenschap(Uri ozZaaktypeUrl);
}

public class ValidateZaakGeautoriseerdEigenschapService(IOpenZaakApiClient openZaakApiClient) : IValidateZaakGeautoriseerdEigenschapService
{
    public async Task<(bool IsValid, Uri? EigenschapUrl)> ValidateAndGetEigenschap(Uri ozZaaktypeUrl)
    {
        var eigenschappen = await openZaakApiClient.GetEigenschappenForZaaktype(ozZaaktypeUrl);

        var eigenschap = eigenschappen.FirstOrDefault(e =>
            string.Equals(e.Naam, MigrateZaak.ZaakGeautoriseerd.EigenschapNaam, StringComparison.Ordinal));

        return eigenschap is null ? (false, null) : (true, new Uri(eigenschap.Url));
    }
}
