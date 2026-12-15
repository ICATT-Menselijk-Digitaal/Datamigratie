using Datamigratie.Common.Services.Det.Models;
using Datamigratie.Common.Services.OpenZaak.Models;
using Datamigratie.Data;
using Microsoft.EntityFrameworkCore;

namespace Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.ValidateMappings.Vertrouwelijkheid;

public interface IValidateVertrouwelijkheidMappingsService
{
    Task<(bool IsValid, Dictionary<bool, ZaakVertrouwelijkheidaanduiding> Mappings)> ValidateAndGetVertrouwelijkheidMappings(DetZaaktypeDetail detZaaktype, Guid zaaktypeVersieMappingId);
}

public class ValidateVertrouwelijkheidMappingsService(
    DatamigratieDbContext context) : IValidateVertrouwelijkheidMappingsService
{
    public async Task<(bool IsValid, Dictionary<bool, ZaakVertrouwelijkheidaanduiding> Mappings)> ValidateAndGetVertrouwelijkheidMappings(DetZaaktypeDetail detZaaktype, Guid zaaktypeVersieMappingId)
    {
        var mappings = await context.VertrouwelijkheidMappings
            .Where(m => m.ZaaktypeVersieMappingId == zaaktypeVersieMappingId)
            .ToListAsync();

        var mappingDictionary = mappings.ToDictionary(
            m => m.DetVertrouwelijkheid,
            m => Enum.Parse<ZaakVertrouwelijkheidaanduiding>(m.OzVertrouwelijkheidaanduiding));

        // Check if both true and false are mapped
        var allMapped = mappingDictionary.ContainsKey(true) && mappingDictionary.ContainsKey(false);

        return (allMapped, mappingDictionary);
    }
}
