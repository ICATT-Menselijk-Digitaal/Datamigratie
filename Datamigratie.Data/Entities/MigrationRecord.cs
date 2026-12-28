using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Datamigratie.Data.Entities;

public class MigrationRecord
{
    public const int MaxErrorDetailsLength = 10000;

    [Key]
    public int Id { get; set; }
    
    [Required]
    public int MigrationId { get; set; }
    
    public Migration Migration { get; set; } = null!;
    
    [Required]
    public required string DetZaaknummer { get; set; }
    
    public string? OzZaaknummer { get; set; }
    
    [Required]
    public bool IsSuccessful { get; set; }
    
    public string? ErrorTitle { get; set; }
    
    [MaxLength(MaxErrorDetailsLength)]
    public string? ErrorDetails { get; set; }
    
    public int? StatusCode { get; set; }

    /// <summary>
    /// The selectielijst year of the OZ zaaktype version the zaak was migrated with.
    /// A value, not a reference to the mapping, so the history stays when the mapping changes.
    /// Null when the zaak failed before a version was chosen.
    /// </summary>
    public int? SelectielijstJaar { get; set; }

    /// <summary>
    /// The OZ zaaktype version the zaak was migrated with. Null when the zaak failed before a version was chosen.
    /// </summary>
    public Guid? OzZaaktypeVersieId { get; set; }

    /// <summary>
    /// Whether the zaak has zaakspecifieke autorisatie in the e-Suite; such zaken got the zaakeigenschap ZAAK_GEAUTORISEERD in OZ.
    /// </summary>
    public bool GeautoriseerdVoorMedewerkers { get; set; }

    /// <summary>
    /// The e-Suite usernames authorised for the zaak, as they were at migration. Only filled when <see cref="GeautoriseerdVoorMedewerkers"/> is set; empty when the e-Suite has none.
    /// </summary>
    public List<string>? GeautoriseerdeMedewerkers { get; set; }
    
    [Required]
    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
}
