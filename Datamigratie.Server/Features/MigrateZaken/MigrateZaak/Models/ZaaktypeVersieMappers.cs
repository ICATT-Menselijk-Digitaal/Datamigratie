using Datamigratie.Server.Features.MigrateZaken.MigrateZaak.Grondslag;

namespace Datamigratie.Server.Features.MigrateZaken.MigrateZaak.Models
{
    /// <summary>
    /// The mappers of one OZ zaaktype version. A zaak is migrated with the version of its selectielijst year.
    /// </summary>
    public class ZaaktypeVersieMappers
    {
        public required int SelectielijstJaar { get; init; }

        public required Guid OzZaaktypeVersieId { get; init; }

        public required Mappers Mappers { get; init; }

        public required SelectielijstGrondslag Grondslag { get; init; }

        /// <summary>
        /// The eigenschap <see cref="ZaakGeautoriseerd.EigenschapNaam"/> of this OZ zaaktype version, added to zaken with zaakspecifieke autorisatie.
        /// </summary>
        public required Uri ZaakGeautoriseerdEigenschapUrl { get; init; }
    }
}
