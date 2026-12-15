using Datamigratie.Common.Config;
using Datamigratie.Common.Services.Det.Models;
using Datamigratie.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.PdfInformatieobjecttype;

public interface IValidatePdfInformatieobjecttypeMappingService
{
    Task<(bool IsValid, Uri? OzInformatieobjecttypeUri)> ValidateAndGetPdfInformatieobjecttypeMapping(DetZaaktypeDetail detZaaktype, Guid zaaktypeVersieMappingId);
}

public class ValidatePdfInformatieobjecttypeMappingService(
    DatamigratieDbContext context,
    IOptions<OpenZaakApiOptions> openZaakOptions) : IValidatePdfInformatieobjecttypeMappingService
{
    private readonly string _openZaakBaseUrl = openZaakOptions.Value.BaseUrl;

    public async Task<(bool IsValid, Uri? OzInformatieobjecttypeUri)> ValidateAndGetPdfInformatieobjecttypeMapping(DetZaaktypeDetail detZaaktype, Guid zaaktypeVersieMappingId)
    {
        var mapping = await context.PdfInformatieobjecttypeMappings
            .Where(m => m.ZaaktypeVersieMappingId == zaaktypeVersieMappingId)
            .FirstOrDefaultAsync();

        return mapping is null
            ? (false, null)
            : (true, new Uri($"{_openZaakBaseUrl}catalogi/api/v1/informatieobjecttypen/{mapping.OzInformatieobjecttypeId}"));
    }
}
