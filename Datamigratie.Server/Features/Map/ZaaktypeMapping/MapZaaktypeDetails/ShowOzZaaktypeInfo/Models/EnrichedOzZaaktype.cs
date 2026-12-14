using Datamigratie.Common.Services.OpenZaak.Models;
using Datamigratie.Server.Shared.Models;

namespace Datamigratie.Server.Features.Map.ZaaktypeMapping.MapZaaktypeDetails.ShowOzZaaktypeInfo.Models
{
    public class EnrichedOzZaaktype
    {
        public required string Url { get; set; }

        public required Guid Id { get; set; }

        public required string Identificatie { get; set; }

        public required string Omschrijving { get; set; }

        public required DateOnly Versiedatum { get; set; }

        public required DateOnly BeginGeldigheid { get; set; }

        /// <summary>
        /// Null while the version is still valid.
        /// </summary>
        public DateOnly? EindeGeldigheid { get; set; }

        /// <summary>
        /// The selectielijst procestype of this version; null when the version has none, or the Selectielijst API doesn't know it
        /// or can't be reached.
        /// </summary>
        public OzZaaktypeProcestype? SelectielijstProcestype { get; set; }

        public List<OzStatustype> Statustypes { get; set; } = [];

        public List<OzResultaattype> Resultaattypen { get; set; } = [];

        public List<OzInformatieobjecttype> Informatieobjecttypen { get; set; } = [];

        public List<OzBesluittype> Besluittypen { get; set; } = [];

        public List<OzRoltype> Roltypen { get; set; } = [];

        public List<ZaaktypeOptionItem> OzZaakVertrouwelijkheidaanduidingen { get; set; } = [];

        public List<ZaaktypeOptionItem> OzDocumentVertrouwelijkheidaanduidingen { get; set; } = [];
    }

    /// <summary>
    /// The selectielijst procestype of a zaaktype version, e.g. 6 "Verzoeken behandelen" of 2017.
    /// </summary>
    public class OzZaaktypeProcestype
    {
        public required int Nummer { get; set; }

        public required string Naam { get; set; }

        public required int Jaar { get; set; }
    }
}
