using System.Text.RegularExpressions;

namespace Datamigratie.Server.Features.MigrateZaken.MigrateZaak.Grondslag
{
    /// <summary>
    /// The grondslag of a zaak as read from its e-Suite selectielijstItemNaam, e.g. "6.1 2017 Ingewilligd".
    /// </summary>
    /// <param name="Nummer">Domain with subdomain(s), e.g. "6.1" or "1.1.1"</param>
    /// <param name="Jaar">Selectielijst year, e.g. 2017</param>
    public record SelectielijstItem(string Nummer, int Jaar)
    {
        /// <summary>
        /// The domain part of the number, e.g. 6 for "6.1". It matches the procestype nummer in the Selectielijst API.
        /// </summary>
        public int Domein => int.Parse(Nummer.Split('.')[0]);
    }

    public static partial class SelectielijstItemParser
    {
        /// <summary>
        /// Reads the selectielijst number and year from a selectielijstItemNaam.
        /// </summary>
        /// <exception cref="GrondslagException">The item is empty, or has no number, no subdomain or no year</exception>
        public static SelectielijstItem Parse(string? selectielijstItemNaam)
        {
            if (string.IsNullOrWhiteSpace(selectielijstItemNaam))
            {
                throw new GrondslagException("De zaak heeft geen selectielijstitem.");
            }

            var nummer = NummerRegex().Match(selectielijstItemNaam);
            if (!nummer.Success)
            {
                throw new GrondslagException($"Selectielijstitem '{selectielijstItemNaam}' bevat geen selectielijstnummer zoals 6.1.");
            }

            if (!nummer.Value.Contains('.'))
            {
                throw new GrondslagException($"Selectielijstitem '{selectielijstItemNaam}' bevat alleen domein {nummer.Value}, zonder subdomein.");
            }

            var jaar = JaarRegex().Match(selectielijstItemNaam);
            if (!jaar.Success)
            {
                throw new GrondslagException($"Selectielijstitem '{selectielijstItemNaam}' bevat geen jaar.");
            }

            return new SelectielijstItem(nummer.Value, int.Parse(jaar.Value));
        }

        /// <summary>
        /// A domain of 1 to 3 digits with optional subdomains, e.g. 6, 6.1 or 1.1.1. A year (4 digits) never matches.
        /// </summary>
        [GeneratedRegex(@"(?<![\d.])\d{1,3}(?:\.\d{1,3})*(?![\d.])")]
        private static partial Regex NummerRegex();

        /// <summary>
        /// A year of 4 digits that is not part of a number, e.g. 2017.
        /// </summary>
        [GeneratedRegex(@"(?<![\d.])\d{4}(?![\d.])")]
        private static partial Regex JaarRegex();
    }

    /// <summary>
    /// The grondslag of a zaak is missing or does not fit the zaaktype in OpenZaak. The message is meant for the migration log.
    /// </summary>
    public class GrondslagException(string message) : Exception(message);
}
