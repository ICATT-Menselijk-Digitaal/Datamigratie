using Datamigratie.Common.Services.OpenZaak.Models;

namespace Datamigratie.Server.Features.Map.ZaaktypeMapping.MapZaaktypen
{
    /// <summary>
    /// The versions of one OZ zaaktype share its identificatie and catalogus.
    /// </summary>
    public static class OzZaaktypeVersies
    {
        /// <summary>
        /// Picks the newest of the published versions of one zaaktype.
        /// Published versions of a zaaktype never overlap in validity, so the latest start is the newest version.
        /// </summary>
        /// <exception cref="InvalidOperationException">There are no versions</exception>
        public static OzZaaktype Newest(this IEnumerable<OzZaaktype> versies) =>
            versies.MaxBy(v => v.BeginGeldigheid)
            ?? throw new InvalidOperationException("A zaaktype without versions has no newest version.");
    }
}
