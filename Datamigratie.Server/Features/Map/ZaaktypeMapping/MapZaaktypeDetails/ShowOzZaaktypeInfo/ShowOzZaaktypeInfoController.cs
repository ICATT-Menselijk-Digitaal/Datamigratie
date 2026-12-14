using Datamigratie.Common.Services.OpenZaak;
using Datamigratie.Common.Services.Selectielijst;
using Datamigratie.Server.Constants;
using Datamigratie.Server.Features.Map.ZaaktypeMapping.MapZaaktypeDetails.ShowOzZaaktypeInfo.Models;
using Microsoft.AspNetCore.Mvc;

namespace Datamigratie.Server.Features.Map.ZaaktypeMapping.MapZaaktypeDetails.ShowOzZaaktypeInfo
{
    [ApiController]
    [Route("api/oz/zaaktypen")]
    public class ShowOzZaaktypeInfoController(
        IOpenZaakApiClient openZaakApiClient,
        ISelectielijstApiClient selectielijstApiClient,
        ILogger<ShowOzZaaktypeInfoController> logger) : ControllerBase
    {
        [HttpGet("{zaaktypeUuid}")]
        public async Task<ActionResult<EnrichedOzZaaktype>> GetZaaktype(Guid zaaktypeUuid)
        {
            var ozZaaktype = await openZaakApiClient.GetZaaktype(zaaktypeUuid);

            if (ozZaaktype == null)
            {
                return NotFound();
            }

            var ozStatustypes = await openZaakApiClient.GetStatustypesForZaaktype(new Uri(ozZaaktype.Url));
            var ozResultaattypes = await openZaakApiClient.GetResultaattypenForZaaktype(new Uri(ozZaaktype.Url));
            var ozInformatieobjecttypen = await openZaakApiClient.GetInformatieobjecttypenForZaaktype(new Uri(ozZaaktype.Url));
            var ozBesluittypen = await openZaakApiClient.GetBesluittypenForZaaktype(new Uri(ozZaaktype.Url));
            var ozRoltypen = await openZaakApiClient.GetRoltypesForZaaktype(new Uri(ozZaaktype.Url));

            var enrichedOzZaaktype = new EnrichedOzZaaktype
            {
                Url = ozZaaktype.Url,
                Id = ozZaaktype.Id,
                Identificatie = ozZaaktype.Identificatie,
                Statustypes = ozStatustypes.OrderBy(st => st.Volgnummer).ToList(),
                Resultaattypen = ozResultaattypes,
                Informatieobjecttypen = ozInformatieobjecttypen,
                Besluittypen = ozBesluittypen,
                Roltypen = ozRoltypen,
                Omschrijving = ozZaaktype.Omschrijving,
                Versiedatum = ozZaaktype.Versiedatum,
                BeginGeldigheid = ozZaaktype.BeginGeldigheid,
                EindeGeldigheid = ozZaaktype.EindeGeldigheid,
                SelectielijstProcestype = await GetProcestypeAsync(ozZaaktype.SelectielijstProcestype),
                OzZaakVertrouwelijkheidaanduidingen = [.. MappingConstants.OzZaakVertrouwelijkheidaanduiding.Options],
                OzDocumentVertrouwelijkheidaanduidingen = [.. MappingConstants.OzDocumentVertrouwelijkheidaanduiding.Options]
            };

            return enrichedOzZaaktype;
        }

        /// <summary>
        /// The procestype is only shown to the user, so the mapping screen still works without it when the Selectielijst API
        /// can't be reached.
        /// </summary>
        private async Task<OzZaaktypeProcestype?> GetProcestypeAsync(string? procestypeUrl)
        {
            if (string.IsNullOrEmpty(procestypeUrl))
            {
                return null;
            }

            try
            {
                var procestype = await selectielijstApiClient.GetProcestype(new Uri(procestypeUrl));
                return procestype is null ? null : new OzZaaktypeProcestype
                {
                    Nummer = procestype.Nummer,
                    Naam = procestype.Naam,
                    Jaar = procestype.Jaar
                };
            }
            // HttpClient reports a timeout as a TaskCanceledException
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                logger.LogWarning(ex, "Selectielijst procestype {ProcestypeUrl} could not be retrieved", procestypeUrl);
                return null;
            }
        }
    }
}
