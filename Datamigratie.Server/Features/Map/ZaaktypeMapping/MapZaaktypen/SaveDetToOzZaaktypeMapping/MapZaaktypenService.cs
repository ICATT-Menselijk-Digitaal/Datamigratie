using Datamigratie.Common.Config;
using Datamigratie.Common.Services.Det;
using Datamigratie.Common.Services.OpenZaak;
using Datamigratie.Common.Services.OpenZaak.Models;
using Datamigratie.Common.Services.Selectielijst;
using Datamigratie.Common.Services.Selectielijst.Models;
using Datamigratie.Data;
using Datamigratie.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Datamigratie.Server.Features.Map.ZaaktypeMapping.MapZaaktypen.SaveDetToOzZaaktypeMapping
{
    public interface IMapZaaktypenService
    {
        Task CreateZaaktypenMapping(string detZaaktypeId, string ozZaaktypeIdentificatie, Guid ozCatalogusId);

        Task UpdateZaaktypenMapping(string detZaaktypeId, string ozZaaktypeIdentificatie, Guid ozCatalogusId);
    }

    public class MapZaaktypenService(
        IOpenZaakApiClient openZaakApiClient,
        IDetApiClient detApiClient,
        ISelectielijstApiClient selectielijstApiClient,
        IOptions<OpenZaakApiOptions> openZaakOptions,
        DatamigratieDbContext context) : IMapZaaktypenService
    {
        private readonly string _openZaakBaseUrl = openZaakOptions.Value.BaseUrl;

        public async Task CreateZaaktypenMapping(string detZaaktypeId, string ozZaaktypeIdentificatie, Guid ozCatalogusId)
        {
            await ValidateDetZaaktypeExistsAsync(detZaaktypeId);

            var existingMapping = await context.Mappings
                .AnyAsync(m => m.DetZaaktypeId == detZaaktypeId);

            if (existingMapping)
            {
                throw new InvalidOperationException($"Mapping for Det zaaktype ID '{detZaaktypeId}' already exists, update instead");
            }

            var mappingId = Guid.NewGuid();
            var versies = await GetNewestVersiePerSelectielijstJaarAsync(ozZaaktypeIdentificatie, ozCatalogusId, mappingId);

            context.Mappings.Add(new ZaaktypenMapping
            {
                Id = mappingId,
                DetZaaktypeId = detZaaktypeId,
                OzZaaktypeIdentificatie = ozZaaktypeIdentificatie,
                OzCatalogusId = ozCatalogusId,
                Versies = versies
            });

            await context.SaveChangesAsync();
        }

        public async Task UpdateZaaktypenMapping(string detZaaktypeId, string ozZaaktypeIdentificatie, Guid ozCatalogusId)
        {
            var currentMapping = await context.Mappings
                .FirstOrDefaultAsync(m => m.DetZaaktypeId == detZaaktypeId) ?? throw new InvalidOperationException($"Mapping for Det zaaktype ID '{detZaaktypeId}' does not exist.");

            // The same OZ zaaktype yields the same versions per selectielijst year, so nothing changes
            var isSameOzZaaktype = currentMapping.OzZaaktypeIdentificatie == ozZaaktypeIdentificatie
                && currentMapping.OzCatalogusId == ozCatalogusId;

            if (isSameOzZaaktype)
            {
                return;
            }

            // Determine the new versions before deleting anything, so a failure leaves the current mapping intact
            var versies = await GetNewestVersiePerSelectielijstJaarAsync(ozZaaktypeIdentificatie, ozCatalogusId, currentMapping.Id);

            await RemoveVersiesWithMappingsAsync(currentMapping.Id);
            context.ZaaktypeVersieMappings.AddRange(versies);

            currentMapping.OzZaaktypeIdentificatie = ozZaaktypeIdentificatie;
            currentMapping.OzCatalogusId = ozCatalogusId;

            await context.SaveChangesAsync();
        }

        /// <summary>
        /// Takes the published versions of the OZ zaaktype and keeps the newest version per selectielijst year.
        /// Versions without a selectielijst procestype are ignored, because no selectielijst year can be derived from them.
        /// </summary>
        private async Task<List<ZaaktypeVersieMapping>> GetNewestVersiePerSelectielijstJaarAsync(string identificatie, Guid catalogusId, Guid zaaktypenMappingId)
        {
            var catalogusUrl = $"{_openZaakBaseUrl}catalogi/api/v1/catalogussen/{catalogusId}";
            var publishedVersies = await openZaakApiClient.GetPublishedZaaktypeVersies(identificatie, catalogusUrl);

            if (publishedVersies.Count == 0)
            {
                throw new ZaaktypeVersiesException(
                    $"Zaaktype '{identificatie}' heeft geen gepubliceerde versie in de opgegeven catalogus.");
            }

            var versiesMetJaar = new List<(int Jaar, OzZaaktype Versie)>();
            var jaarPerProcestype = new Dictionary<string, int>();

            // iterate through all versions, IGNORING those without a selectielijst procestype
            foreach (var versie in publishedVersies.Where(v => !string.IsNullOrEmpty(v.SelectielijstProcestype)))
            {
                var procestypeUrl = versie.SelectielijstProcestype!;

                if (!jaarPerProcestype.TryGetValue(procestypeUrl, out var jaar))
                {
                    var procestype = await GetProcestypeAsync(procestypeUrl)
                        ?? throw new ZaaktypeVersiesException(
                            $"Het selectielijst procestype '{procestypeUrl}' van zaaktype '{identificatie}' is niet gevonden in de Selectielijst API.");
                    jaar = procestype.Jaar;
                    jaarPerProcestype[procestypeUrl] = jaar;
                }

                versiesMetJaar.Add((jaar, versie));
            }

            if (versiesMetJaar.Count == 0)
            {
                throw new ZaaktypeVersiesException(
                    $"Zaaktype '{identificatie}' heeft geen gepubliceerde versie met een selectielijst procestype.");
            }

            return [.. versiesMetJaar
                .GroupBy(v => v.Jaar)
                .OrderBy(jaarGroep => jaarGroep.Key)
                .Select(jaarGroep => new ZaaktypeVersieMapping
                {
                    ZaaktypenMappingId = zaaktypenMappingId,
                    SelectielijstJaar = jaarGroep.Key,
                    OzZaaktypeVersieId = jaarGroep.Select(v => v.Versie).Newest().Id
                })];
        }

        /// <summary>
        /// Gets the procestype from the Selectielijst API.
        /// </summary>
        /// <returns>The procestype, or null if the Selectielijst API does not know the URL</returns>
        /// <exception cref="ZaaktypeVersiesException">The Selectielijst API can't be reached or returns an error</exception>
        private async Task<SelectielijstProcestype?> GetProcestypeAsync(string procestypeUrl)
        {
            try
            {
                return await selectielijstApiClient.GetProcestype(new Uri(procestypeUrl));
            }
            // HttpClient reports a timeout as a TaskCanceledException
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                throw new ZaaktypeVersiesException(
                    "De Selectielijst API is niet bereikbaar, daardoor kan het selectielijstjaar van de zaaktypeversies niet worden bepaald. Probeer het later opnieuw.");
            }
        }

        private async Task RemoveVersiesWithMappingsAsync(Guid zaaktypenMappingId)
        {
            // The database cascades these deletes, but removing them explicitly keeps the change tracker consistent
            context.StatusMappings.RemoveRange(await context.StatusMappings.Where(m => m.ZaaktypeVersieMapping.ZaaktypenMappingId == zaaktypenMappingId).ToListAsync());
            context.ResultaattypeMappings.RemoveRange(await context.ResultaattypeMappings.Where(m => m.ZaaktypeVersieMapping.ZaaktypenMappingId == zaaktypenMappingId).ToListAsync());
            context.RoltypeMappings.RemoveRange(await context.RoltypeMappings.Where(m => m.ZaaktypeVersieMapping.ZaaktypenMappingId == zaaktypenMappingId).ToListAsync());
            context.DocumenttypeMappings.RemoveRange(await context.DocumenttypeMappings.Where(m => m.ZaaktypeVersieMapping.ZaaktypenMappingId == zaaktypenMappingId).ToListAsync());
            context.BesluittypeMappings.RemoveRange(await context.BesluittypeMappings.Where(m => m.ZaaktypeVersieMapping.ZaaktypenMappingId == zaaktypenMappingId).ToListAsync());
            context.PdfInformatieobjecttypeMappings.RemoveRange(await context.PdfInformatieobjecttypeMappings.Where(m => m.ZaaktypeVersieMapping.ZaaktypenMappingId == zaaktypenMappingId).ToListAsync());
            context.VertrouwelijkheidMappings.RemoveRange(await context.VertrouwelijkheidMappings.Where(m => m.ZaaktypeVersieMapping.ZaaktypenMappingId == zaaktypenMappingId).ToListAsync());
            context.PublicatieNiveauMappings.RemoveRange(await context.PublicatieNiveauMappings.Where(m => m.ZaaktypeVersieMapping.ZaaktypenMappingId == zaaktypenMappingId).ToListAsync());
            context.ZaaktypeVersieMappings.RemoveRange(await context.ZaaktypeVersieMappings.Where(v => v.ZaaktypenMappingId == zaaktypenMappingId).ToListAsync());
        }

        private async Task ValidateDetZaaktypeExistsAsync(string detZaaktypeId)
        {
            var zaaktype = await detApiClient.GetZaaktype(detZaaktypeId);

            if (zaaktype == null)
            {
                throw new InvalidOperationException($"OpenZaak zaaktype with ID '{detZaaktypeId}' was not found");
            }
        }
    }

    /// <summary>
    /// The versions per selectielijst year could not be determined. The message is meant for the user.
    /// </summary>
    public class ZaaktypeVersiesException(string message) : Exception(message);
}
