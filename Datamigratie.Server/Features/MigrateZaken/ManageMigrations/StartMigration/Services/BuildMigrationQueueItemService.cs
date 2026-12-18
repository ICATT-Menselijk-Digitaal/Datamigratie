using System.Diagnostics;
using System.Security.Cryptography;
using Datamigratie.Common.Config;
using Datamigratie.Common.Services.Det;
using Datamigratie.Common.Services.Det.Models;
using Datamigratie.Common.Services.OpenZaak.Models;
using Datamigratie.Data;
using Datamigratie.Data.Entities;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.Queues.Items;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.Besluittype;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.Documentstatus;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.Documenttype;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.PdfInformatieobjecttype;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.PublicatieNiveau;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.Resultaat;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.Roltype;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.Status;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.ZaakGeautoriseerd;
using Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.Vertrouwelijkheid;
using Datamigratie.Server.Features.MigrateZaken.MigrateZaak.Mappers;
using Datamigratie.Server.Features.MigrateZaken.MigrateZaak.Models;
using Datamigratie.Server.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.Services;

public interface IBuildMigrationQueueItemService
{
    Task<MigrationQueueItem> ValidateAndBuildAsync(string detZaaktypeId, IZakenSelector zakenSelector);
}

public class BuildMigrationQueueItemService(
    DatamigratieDbContext dbContext,
    IDetApiClient detApiClient,
    IValidateStatusMappingsService validateStatusMappingsService,
    IValidateResultaattypeMappingsService validateResultaattypeMappingsService,
    IValidateDocumentstatusMappingsService validateDocumentstatusMappingsService,
    IValidatePublicatieNiveauMappingsService validatePublicatieNiveauMappingsService,
    IValidateDocumenttypeMappingsService validateDocumenttypeMappingsService,
    IValidateVertrouwelijkheidMappingsService validateVertrouwelijkheidMappingsService,
    IValidateBesluittypeMappingsService validateBesluittypeMappingsService,
    IValidatePdfInformatieobjecttypeMappingService validatePdfInformatieobjecttypeMappingService,
    IValidateRoltypeMappingsService validateRoltypeMappingsService,
    IValidateZaakGeautoriseerdEigenschapService validateZaakGeautoriseerdEigenschapService,
    IGetSelectielijstGrondslagService getSelectielijstGrondslagService,
    IOptions<OpenZaakApiOptions> openZaakOptions) : IBuildMigrationQueueItemService
{
    private readonly string _openZaakBaseUrl = openZaakOptions.Value.BaseUrl;
    public async Task<MigrationQueueItem> ValidateAndBuildAsync(string detZaaktypeId, IZakenSelector zakenSelector)
    {
        var detZaaktype = await detApiClient.GetZaaktypeDetail(detZaaktypeId)
            ?? throw new InvalidOperationException($"DET Zaaktype '{detZaaktypeId}' not found.");

        var versies = await dbContext.ZaaktypeVersieMappings
            .Where(v => v.ZaaktypenMapping.DetZaaktypeId == detZaaktype.FunctioneleIdentificatie)
            .OrderBy(v => v.SelectielijstJaar)
            .ToListAsync();

        if (versies.Count == 0)
        {
            throw new InvalidOperationException("No zaaktype mapping found. Please configure the zaaktype mapping first.");
        }

        var rsin = await GetRsinAsync();
        var documentstatusMappings = await GetDocumentstatusMappingsAsync();
        var kenmerk = CreateDatamigratieKenmerk(detZaaktype.FunctioneleIdentificatie);

        // Every version must be fully mapped before the migration can start
        var versieMappers = new List<ZaaktypeVersieMappers>();
        foreach (var versie in versies)
        {
            var resultaattypeMappings = await GetResultaattypeMappingsAsync(detZaaktype, versie);

            versieMappers.Add(new ZaaktypeVersieMappers
            {
                SelectielijstJaar = versie.SelectielijstJaar,
                OzZaaktypeVersieId = versie.OzZaaktypeVersieId,
                Mappers = await BuildMappersAsync(detZaaktype, versie, resultaattypeMappings, rsin, documentstatusMappings, kenmerk),
                Grondslag = await getSelectielijstGrondslagService.GetAsync(versie.OzZaaktypeVersieId, versie.SelectielijstJaar, resultaattypeMappings),
                ZaakGeautoriseerdEigenschapUrl = await GetZaakGeautoriseerdEigenschapUrlAsync(versie)
            });
        }

        return new MigrationQueueItem
        {
            DetZaaktypeId = detZaaktypeId,
            ZakenSelector = zakenSelector,
            Versies = versieMappers
        };
    }

    private async Task<Mappers> BuildMappersAsync(
        DetZaaktypeDetail detZaaktype,
        ZaaktypeVersieMapping versie,
        Dictionary<string, Uri> resultaattypeMappings,
        string rsin,
        Dictionary<string, DocumentStatus> documentstatusMappings,
        OzZaakKenmerk kenmerk)
    {
        var ozZaaktypeUrl = new Uri($"{_openZaakBaseUrl}catalogi/api/v1/zaaktypen/{versie.OzZaaktypeVersieId}");

        return new Mappers
        {
            StatusMapper = new StatusMapper(await GetStatusMappingsAsync(detZaaktype, versie)),
            ResultaatMapper = new ResultaatMapper(resultaattypeMappings),
            ZaakMapper = new ZaakMapper(rsin, ozZaaktypeUrl, await GetVertrouwelijkheidMappingsAsync(detZaaktype, versie), kenmerk),
            DocumentMapper = new DocumentMapper(
                rsin,
                documentstatusMappings,
                await GetPublicatieNiveauMappingsAsync(detZaaktype, versie),
                await GetDocumenttypeMappingsAsync(detZaaktype, versie)),
            BesluitMapper = new BesluitMapper(rsin, await GetBesluittypeMappingsAsync(detZaaktype, versie)),
            PdfMapper = new PdfMapper(rsin, await GetPdfInformatieobjecttypeUriAsync(detZaaktype, versie)),
            RolMapper = new RolMapper(await GetRoltypeMappingsAsync(detZaaktype.FunctioneleIdentificatie, versie))
        };
    }

    private async Task<string> GetRsinAsync()
    {
        var rsin = await dbContext.RsinConfigurations
            .Select(x => x.Rsin)
            .FirstOrDefaultAsync()
            ?? throw new InvalidOperationException("Geen rsin configuratie gevonden.");

        RsinValidator.ValidateRsin(rsin);

        return rsin;
    }

    private async Task<Dictionary<string, Uri>> GetStatusMappingsAsync(DetZaaktypeDetail detZaaktype, ZaaktypeVersieMapping versie)
    {
        var (isValid, mappings) = await validateStatusMappingsService.ValidateAndGetStatusMappings(detZaaktype, versie.Id);
        return isValid ? mappings
            : throw new InvalidOperationException($"Not all DET statuses have been mapped to OZ statuses for selectielijst year {versie.SelectielijstJaar}. Please configure status mappings first.");
    }

    private async Task<Dictionary<string, Uri>> GetResultaattypeMappingsAsync(DetZaaktypeDetail detZaaktype, ZaaktypeVersieMapping versie)
    {
        var (isValid, mappings) = await validateResultaattypeMappingsService.ValidateAndGetResultaattypeMappings(detZaaktype, versie.Id);
        return isValid ? mappings
            : throw new InvalidOperationException($"Not all DET Resultaattypen have been mapped to OZ resultaattypen for selectielijst year {versie.SelectielijstJaar}. Please configure resultaattypen mappings first.");
    }

    private async Task<Dictionary<string, DocumentStatus>> GetDocumentstatusMappingsAsync()
    {
        var (isValid, mappings) = await validateDocumentstatusMappingsService.ValidateAndGetDocumentstatusMappings();
        return isValid ? mappings
            : throw new InvalidOperationException("Not all DET document statuses have been mapped to OZ document statuses. Please configure document status mappings first.");
    }

    private async Task<Dictionary<string, DocumentVertrouwelijkheidaanduiding>> GetPublicatieNiveauMappingsAsync(DetZaaktypeDetail detZaaktype, ZaaktypeVersieMapping versie)
    {
        var (isValid, mappings) = await validatePublicatieNiveauMappingsService.ValidateAndGetPublicatieNiveauMappings(detZaaktype, versie.Id);
        return isValid ? mappings
            : throw new InvalidOperationException($"Not all publicatieniveaus have been mapped for selectielijst year {versie.SelectielijstJaar}. Please configure publicatieniveau mappings first.");
    }

    private async Task<Dictionary<string, Uri>> GetDocumenttypeMappingsAsync(DetZaaktypeDetail detZaaktype, ZaaktypeVersieMapping versie)
    {
        var (isValid, mappings) = await validateDocumenttypeMappingsService.ValidateAndGetDocumenttypeMappings(detZaaktype, versie.Id);
        return isValid ? mappings
            : throw new InvalidOperationException($"Not all documenttypes have been mapped for selectielijst year {versie.SelectielijstJaar}. Please configure documenttype mappings first.");
    }

    private async Task<Dictionary<bool, ZaakVertrouwelijkheidaanduiding>> GetVertrouwelijkheidMappingsAsync(DetZaaktypeDetail detZaaktype, ZaaktypeVersieMapping versie)
    {
        var (isValid, mappings) = await validateVertrouwelijkheidMappingsService.ValidateAndGetVertrouwelijkheidMappings(detZaaktype, versie.Id);
        return isValid ? mappings
            : throw new InvalidOperationException($"Not all vertrouwelijkheid values have been mapped for selectielijst year {versie.SelectielijstJaar}. Please configure vertrouwelijkheid mappings first.");
    }

    private async Task<Dictionary<string, Uri>> GetBesluittypeMappingsAsync(DetZaaktypeDetail detZaaktype, ZaaktypeVersieMapping versie)
    {
        var (isValid, mappings) = await validateBesluittypeMappingsService.ValidateAndGetBesluittypeMappings(detZaaktype, versie.Id);
        return isValid ? mappings
            : throw new InvalidOperationException($"Not all DET besluittypen have been mapped to OZ besluittypen for selectielijst year {versie.SelectielijstJaar}. Please configure besluittype mappings first.");
    }

    private async Task<Uri> GetPdfInformatieobjecttypeUriAsync(DetZaaktypeDetail detZaaktype, ZaaktypeVersieMapping versie)
    {
        var (isValid, url) = await validatePdfInformatieobjecttypeMappingService.ValidateAndGetPdfInformatieobjecttypeMapping(detZaaktype, versie.Id);
        return isValid && url is not null ? url
            : throw new InvalidOperationException($"No informatieobjecttype has been configured for the generated PDF for selectielijst year {versie.SelectielijstJaar}. Please configure the PDF informatieobjecttype mapping first.");
    }

    private async Task<Dictionary<DetRolType, Uri>> GetRoltypeMappingsAsync(string detZaaktypeId, ZaaktypeVersieMapping versie)
    {
        var (isValid, mappings) = await validateRoltypeMappingsService.ValidateAndGetRoltypeMappings(detZaaktypeId, versie.Id);
        return isValid ? mappings
            : throw new InvalidOperationException($"Not all DET rollen have been mapped to OZ roltypen for selectielijst year {versie.SelectielijstJaar}. Please configure roltype mappings first.");
    }

    private async Task<Uri> GetZaakGeautoriseerdEigenschapUrlAsync(ZaaktypeVersieMapping versie)
    {
        var ozZaaktypeUrl = new Uri($"{_openZaakBaseUrl}catalogi/api/v1/zaaktypen/{versie.OzZaaktypeVersieId}");
        var (isValid, url) = await validateZaakGeautoriseerdEigenschapService.ValidateAndGetEigenschap(ozZaaktypeUrl);
        return isValid && url is not null ? url
            : throw new InvalidOperationException($"Het OpenZaak-zaaktype voor selectielijstjaar {versie.SelectielijstJaar} heeft geen zaakeigenschap '{MigrateZaak.ZaakGeautoriseerd.EigenschapNaam}'. Voeg deze eigenschap toe aan het zaaktype in OpenZaak voordat u de migratie start.");
    }

    /// <summary>
    /// Creates a new OzZaakKenmerk instance for data migration, using a SHA-1 hash of the specified functional
    /// identifier.
    /// </summary>
    /// <remarks>The generated kenmerk is a hexadecimal string representation of the SHA-1 hash of the input
    /// identifier. SHA-1 was chosen because it results in a 40 character hash, which is exactly the maximum length allowed for a kenmerk. The chance of a collision is extremely low.</remarks>
    /// <param name="detZaaktypeFunctioneleIdentificatie">The functional identifier of the DET zaaktype to be hashed and used as the kenmerk value. Cannot be null.</param>
    /// <returns>An OzZaakKenmerk object with the kenmerk set to the SHA-1 hash of the specified identifier and the bron set to
    /// "Datamigratie".</returns>
    public static OzZaakKenmerk CreateDatamigratieKenmerk(string detZaaktypeFunctioneleIdentificatie)
    {
        const int KenmerkMaxLength = 40;
        var inputBytes = System.Text.Encoding.UTF8.GetBytes(detZaaktypeFunctioneleIdentificatie);
        var hashBytes = SHA1.HashData(inputBytes);
        var kenmerk = Convert.ToHexString(hashBytes);
        Debug.Assert(kenmerk.Length <= KenmerkMaxLength);
        return new OzZaakKenmerk
        {
            Kenmerk = kenmerk,
            Bron = "Datamigratie"
        };
    }
}
