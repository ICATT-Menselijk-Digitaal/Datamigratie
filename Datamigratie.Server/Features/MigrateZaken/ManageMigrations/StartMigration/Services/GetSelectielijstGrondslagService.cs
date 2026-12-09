using Datamigratie.Common.Helpers;
using Datamigratie.Common.Services.OpenZaak;
using Datamigratie.Common.Services.Selectielijst;
using Datamigratie.Server.Features.MigrateZaken.MigrateZaak.Grondslag;

namespace Datamigratie.Server.Features.MigrateZaken.ManageMigrations.StartMigration.Services;

public interface IGetSelectielijstGrondslagService
{
    /// <summary>
    /// Gets the procestype nummer of the OZ zaaktype version and the selectielijstklasse of every mapped OZ resultaattype.
    /// </summary>
    /// <param name="resultaattypeMappings">The OZ resultaattype URL per DET resultaat naam</param>
    /// <exception cref="InvalidOperationException">The selectielijst data of the version can't be found</exception>
    Task<SelectielijstGrondslag> GetAsync(Guid ozZaaktypeVersieId, int selectielijstJaar, IReadOnlyDictionary<string, Uri> resultaattypeMappings);
}

public class GetSelectielijstGrondslagService(
    IOpenZaakApiClient openZaakApiClient,
    ISelectielijstApiClient selectielijstApiClient) : IGetSelectielijstGrondslagService
{
    public async Task<SelectielijstGrondslag> GetAsync(Guid ozZaaktypeVersieId, int selectielijstJaar, IReadOnlyDictionary<string, Uri> resultaattypeMappings)
    {
        var zaaktype = await openZaakApiClient.GetZaaktype(ozZaaktypeVersieId)
            ?? throw new InvalidOperationException($"OZ zaaktype version '{ozZaaktypeVersieId}' for selectielijst year {selectielijstJaar} not found.");

        if (string.IsNullOrEmpty(zaaktype.SelectielijstProcestype))
        {
            throw new InvalidOperationException($"OZ zaaktype version '{ozZaaktypeVersieId}' for selectielijst year {selectielijstJaar} has no selectielijst procestype.");
        }

        var procestype = await selectielijstApiClient.GetProcestype(new Uri(zaaktype.SelectielijstProcestype))
            ?? throw new InvalidOperationException($"Selectielijst procestype '{zaaktype.SelectielijstProcestype}' of the OZ zaaktype version for selectielijst year {selectielijstJaar} not found.");

        var resultaattypen = (await openZaakApiClient.GetResultaattypenForZaaktype(new Uri(zaaktype.Url)))
            .ToDictionary(r => r.Id);

        // several resultaattypen can share a selectielijstklasse, so fetch each one once
        var klasseNummers = new Dictionary<string, string>();
        var klassePerDetResultaat = new Dictionary<string, string>();

        foreach (var (detResultaatNaam, ozResultaattypeUrl) in resultaattypeMappings)
        {
            if (!resultaattypen.TryGetValue(OzUrlToGuidConverter.ExtractUuidFromUrl(ozResultaattypeUrl.ToString()), out var resultaattype))
            {
                throw new InvalidOperationException($"OZ resultaattype '{ozResultaattypeUrl}' mapped for DET resultaat '{detResultaatNaam}' is not part of the OZ zaaktype version for selectielijst year {selectielijstJaar}.");
            }

            if (string.IsNullOrEmpty(resultaattype.Selectielijstklasse))
            {
                throw new InvalidOperationException($"OZ resultaattype '{resultaattype.Omschrijving}' for selectielijst year {selectielijstJaar} has no selectielijstklasse.");
            }

            if (!klasseNummers.TryGetValue(resultaattype.Selectielijstklasse, out var nummer))
            {
                var klasse = await selectielijstApiClient.GetResultaat(new Uri(resultaattype.Selectielijstklasse))
                    ?? throw new InvalidOperationException($"Selectielijstklasse '{resultaattype.Selectielijstklasse}' of OZ resultaattype '{resultaattype.Omschrijving}' for selectielijst year {selectielijstJaar} not found.");
                nummer = klasse.VolledigNummer;
                klasseNummers[resultaattype.Selectielijstklasse] = nummer;
            }

            klassePerDetResultaat[detResultaatNaam] = nummer;
        }

        return new SelectielijstGrondslag
        {
            ProcestypeNummer = procestype.Nummer,
            SelectielijstklassePerDetResultaat = klassePerDetResultaat
        };
    }
}
