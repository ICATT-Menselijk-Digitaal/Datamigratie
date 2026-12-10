using Datamigratie.Common.Config;
using Datamigratie.Common.Services.Det.Models;
using Datamigratie.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.Status;

public interface IValidateStatusMappingsService
{
    Task<(bool IsValid, Dictionary<string, Uri> Mappings)> ValidateAndGetStatusMappings(DetZaaktypeDetail detZaaktype, Guid zaaktypeVersieMappingId);
}

public class ValidateStatusMappingsService(
    DatamigratieDbContext context,
    IOptions<OpenZaakApiOptions> openZaakOptions) : IValidateStatusMappingsService
{
    private readonly string _openZaakBaseUrl = openZaakOptions.Value.BaseUrl;

    public async Task<(bool IsValid, Dictionary<string, Uri> Mappings)> ValidateAndGetStatusMappings(DetZaaktypeDetail detZaaktype, Guid zaaktypeVersieMappingId)
    {
        var detStatuses = detZaaktype.Statussen
            .Select(s => s.Naam)
            .ToList();

        // If no statuses, consider it valid
        if (detStatuses.Count == 0)
        {
            return (true, new Dictionary<string, Uri>());
        }

        var mappings = await context.StatusMappings
            .Where(sm => sm.ZaaktypeVersieMappingId == zaaktypeVersieMappingId)
            .ToListAsync();

        var mappingDictionary = mappings.ToDictionary(
            m => m.DetStatusNaam,
            m => new Uri($"{_openZaakBaseUrl}catalogi/api/v1/statustypen/{m.OzStatustypeId}"));

        // checking if all DET statuses are mapped
        var allMapped = detStatuses.All(status => mappingDictionary.ContainsKey(status));

        return (allMapped, mappingDictionary);
    }
}
