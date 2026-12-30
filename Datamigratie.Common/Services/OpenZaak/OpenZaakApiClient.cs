using System.Net;
using System.Net.Http.Json;
using System.Runtime.Serialization;
using System.Text.Json.Nodes;
using Datamigratie.Common.Helpers;
using Datamigratie.Common.Services.OpenZaak.Models;
using Microsoft.Extensions.Logging;

namespace Datamigratie.Common.Services.OpenZaak
{
    public interface IOpenZaakApiClient
    {
        Task<List<OzZaaktype>> GetAllZaakTypen();

        Task<OzZaaktype?> GetZaaktype(Guid zaaktypeId);

        Task<List<OzZaaktype>> GetPublishedZaaktypeVersies(string identificatie, string catalogusUrl);

        Task<List<OzResultaattype>> GetResultaattypenForZaaktype(Uri zaaktypeUri);

        Task<List<OzStatustype>> GetStatustypesForZaaktype(Uri zaaktypeUri);

        Task<List<OzBesluittype>> GetBesluittypenForZaaktype(Uri zaaktypeUri);

        Task<List<OzRoltype>> GetRoltypesForZaaktype(Uri zaaktypeUri);

        Task<List<OzEigenschap>> GetEigenschappenForZaaktype(Uri zaaktypeUri);

        Task<OzZaak> CreateZaak(CreateOzZaakRequest request);

        Task<OzResultaat> CreateResultaat(CreateOzResultaatRequest request);

        Task<OzStatus> CreateStatus(CreateOzStatusRequest request);

        Task<OzBesluit> CreateBesluit(CreateOzBesluitRequest request);

        Task DeleteZaak(Guid zaakId);

        Task DeleteBesluit(Guid besluitId);

        Task DeleteDocument(Guid documentId);

        Task<List<OzZaak>> GetZakenByIdentificatie(string zaakNummer);

        Task<List<OzBesluit>> GetBesluitenForZaak(Uri zaakUrl);

        Task<List<OzZaakInformatieobject>> GetZaakInformatieobjectenForZaak(Uri zaakUrl);

        Task<List<Uri>> GetInformatieobjecttypenUrlsForZaaktype(Uri zaaktypeUri);

        Task<List<OzInformatieobjecttype>> GetInformatieobjecttypenForZaaktype(Uri zaaktypeUri);

        Task<OzDocument> CreateDocument(OzDocument document);

        Task<OzDocument?> GetDocument(Guid id);

        Task<OzDocument> UpdateDocument(Guid id, OzDocument document);

        Task<string> LockDocument(Guid id, CancellationToken token);

        Task KoppelDocument(OzZaak zaak, OzDocument document, CancellationToken token);

        Task UnlockDocument(Guid id, String? lockToken, CancellationToken token);

        Task UploadBestand(OzDocument document, Stream content, CancellationToken token);

        Task CreateRol(OzCreateRolRequest request, CancellationToken token = default);

        Task CreateZaakeigenschap(Guid zaakId, CreateOzZaakeigenschapRequest request, CancellationToken token = default);
    }

    public class OpenZaakClient : OzPagedApiClient, IOpenZaakApiClient
    {
        private const int DefaultStartingPage = 1;

        private readonly HttpClient _httpClient;
        private readonly ILogger<OpenZaakClient> _logger;

        public OpenZaakClient(HttpClient httpClient, ILogger<OpenZaakClient> logger) : base(httpClient)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        /// <summary>
        /// Gets all zaaktypen with pagination details.
        /// </summary>
        /// <returns>A PagedResponse object containing a list of all Zaaktype objects across all pages.</returns>
        public async Task<List<OzZaaktype>> GetAllZaakTypen()
        {
            var pagedZaaktypen = await GetAllPagedData<OzZaaktype>("catalogi/api/v1/zaaktypen");
            return pagedZaaktypen.Results;
        }

        /// <summary>
        /// Gets one specific zaaktype by its id.
        /// </summary>
        /// <returns>A zaaktype if found</returns>
        public async Task<OzZaaktype?> GetZaaktype(Guid zaaktypeId)
        {
            var endpoint = $"catalogi/api/v1/zaaktypen/{zaaktypeId}";
            var response = await _httpClient.GetAsync(endpoint);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            await response.HandleOpenZaakErrorsAsync();

            return await response.Content.ReadFromJsonAsync<OzZaaktype>()
                ?? throw new SerializationException("Unexpected null response");
        }

        /// <summary>
        /// Gets all published (non-concept) versions of a zaaktype. Versions share the same identificatie within a catalogus.
        /// </summary>
        /// <returns>All published versions, in the order OpenZaak returns them</returns>
        public async Task<List<OzZaaktype>> GetPublishedZaaktypeVersies(string identificatie, string catalogusUrl)
        {
            var query = $"identificatie={Uri.EscapeDataString(identificatie)}" +
                $"&catalogus={Uri.EscapeDataString(catalogusUrl)}" +
                "&status=definitief";
            var pagedZaaktypen = await GetAllPagedData<OzZaaktype>("catalogi/api/v1/zaaktypen", query);
            return pagedZaaktypen.Results;
        }

        /// <summary>
        /// Gets all statustypes for a specific zaaktype.
        /// </summary>
        /// <returns>A list of statustypes for the zaaktype</returns>
        public async Task<List<OzStatustype>> GetStatustypesForZaaktype(Uri zaaktypeUri)
        {
            var endpoint = $"catalogi/api/v1/statustypen?zaaktype={Uri.EscapeDataString(zaaktypeUri.ToString())}";
            var pagedStatustypes = await GetAllPagedData<OzStatustype>(endpoint);
            return pagedStatustypes.Results;
        }

        /// <summary>
        /// Gets all resultaattypen for a specific zaaktype.
        /// </summary>
        /// <returns>A list of resultaattypen for the zaaktype</returns>
        public async Task<List<OzResultaattype>> GetResultaattypenForZaaktype(Uri zaaktypeUri)
        {
            var endpoint = $"catalogi/api/v1/resultaattypen?zaaktype={Uri.EscapeDataString(zaaktypeUri.ToString())}";
            var pagedResultaattypen = await GetAllPagedData<OzResultaattype>(endpoint);
            return pagedResultaattypen.Results;
        }

        /// <summary>
        /// Gets all besluittypen for a specific zaaktype.
        /// </summary>
        /// <returns>A list of besluittypen for the zaaktype</returns>
        public async Task<List<OzBesluittype>> GetBesluittypenForZaaktype(Uri zaaktypeUri)
        {
            var endpoint = $"catalogi/api/v1/besluittypen?zaaktypen={Uri.EscapeDataString(zaaktypeUri.ToString())}";
            var pagedBesluittypen = await GetAllPagedData<OzBesluittype>(endpoint);
            return pagedBesluittypen.Results;
        }

        /// <summary>
        /// Gets all roltypen for a specific zaaktype.
        /// </summary>
        /// <returns>A list of roltypen for the zaaktype</returns>
        public async Task<List<OzRoltype>> GetRoltypesForZaaktype(Uri zaaktypeUri)
        {
            var endpoint = $"catalogi/api/v1/roltypen?zaaktype={Uri.EscapeDataString(zaaktypeUri.ToString())}";
            var pagedRoltypen = await GetAllPagedData<OzRoltype>(endpoint);
            return pagedRoltypen.Results;
        }

        /// <summary>
        /// Gets all eigenschappen for a specific zaaktype.
        /// </summary>
        public async Task<List<OzEigenschap>> GetEigenschappenForZaaktype(Uri zaaktypeUri)
        {
            var endpoint = $"catalogi/api/v1/eigenschappen?zaaktype={Uri.EscapeDataString(zaaktypeUri.ToString())}";
            var pagedEigenschappen = await GetAllPagedData<OzEigenschap>(endpoint);
            return pagedEigenschappen.Results;
        }

        public async Task<List<OzZaak>> GetZakenByIdentificatie(string zaakNummer)
        {
            // uses icontains filter on identificatie field because the search is case-sensitive otherwise
            // currently there is no openzaak filter that allows case-insensitive exact match
            var pagedZaken = await GetAllPagedData<OzZaak>($"zaken/api/v1/zaken", $"identificatie__icontains={zaakNummer}");

            return [.. pagedZaken.Results.Where(z => string.Equals(z.Identificatie, zaakNummer, StringComparison.OrdinalIgnoreCase))];
        }

        /// <summary>
        /// Deletes a zaak from OpenZaak
        /// </summary>
        /// <param name="zaakId">The UUID of the zaak to delete</param>
        /// <exception cref="HttpRequestException">Thrown when OpenZaak returns errors</exception>
        public async Task DeleteZaak(Guid zaakId)
        {
            var endpoint = $"zaken/api/v1/zaken/{zaakId}";
            var response = await _httpClient.DeleteAsync(endpoint);
            _logger.LogWarning("Delete zaak response: {StatusCode}", response.StatusCode);
            await response.HandleOpenZaakErrorsAsync();
        }

        /// <summary>
        /// Deletes a besluit from OpenZaak
        /// </summary>
        /// <param name="besluitId">The UUID of the besluit to delete</param>
        /// <exception cref="HttpRequestException">Thrown when OpenZaak returns errors</exception>
        public async Task DeleteBesluit(Guid besluitId)
        {
            var endpoint = $"besluiten/api/v1/besluiten/{besluitId}";
            var response = await _httpClient.DeleteAsync(endpoint);
            _logger.LogWarning("Delete besluit response: {StatusCode}", response.StatusCode);
            await response.HandleOpenZaakErrorsAsync();
        }

        /// <summary>
        /// Deletes a document (EnkelvoudigInformatieobject) from OpenZaak by its UUID
        /// </summary>
        /// <param name="documentId">The UUID of the document to delete</param>
        /// <exception cref="HttpRequestException">Thrown when OpenZaak returns errors</exception>
        public async Task DeleteDocument(Guid documentId)
        {
            var endpoint = $"documenten/api/v1/enkelvoudiginformatieobjecten/{documentId}";
            var response = await _httpClient.DeleteAsync(endpoint);
            _logger.LogWarning("Delete document response: {StatusCode}", response.StatusCode);
            await response.HandleOpenZaakErrorsAsync();
        }

        /// <summary>
        /// Gets all besluiten for a specific zaak
        /// </summary>
        /// <param name="zaakUrl">The URL of the zaak</param>
        /// <returns>List of besluiten for the zaak</returns>
        public async Task<List<OzBesluit>> GetBesluitenForZaak(Uri zaakUrl)
        {
            var endpoint = $"besluiten/api/v1/besluiten?zaak={Uri.EscapeDataString(zaakUrl.ToString())}";
            var pagedBesluiten = await GetAllPagedData<OzBesluit>(endpoint);
            return pagedBesluiten.Results;
        }

        /// <summary>
        /// Gets all ZaakInformatieobject links for a specific zaak
        /// </summary>
        /// <param name="zaakUrl">The URL of the zaak</param>
        /// <returns>List of ZaakInformatieobject links for the zaak</returns>
        public async Task<List<OzZaakInformatieobject>> GetZaakInformatieobjectenForZaak(Uri zaakUrl)
        {
            var endpoint = $"zaken/api/v1/zaakinformatieobjecten?zaak={Uri.EscapeDataString(zaakUrl.ToString())}";

            var response = await _httpClient.GetAsync(endpoint);
            await response.HandleOpenZaakErrorsAsync();

            var zaakInformatieobjecten = await response.Content.ReadFromJsonAsync<List<OzZaakInformatieobject>>()
                ?? throw new SerializationException("Unexpected null response");

            return zaakInformatieobjecten;
        }

        /// <summary>
        /// Creates a new zaak in OpenZaak
        /// </summary>
        /// <param name="request">The zaak creation request</param>
        /// <returns>The created zaak</returns>
        /// <exception cref="HttpRequestException">Thrown when OpenZaak returns validation errors or other HTTP errors</exception>
        public async Task<OzZaak> CreateZaak(CreateOzZaakRequest request)
        {
            var endpoint = "zaken/api/v1/zaken";

            using var content = JsonContent.Create(request);
            content.Headers.Add("Content-Crs", "EPSG:4326");

            using var response = await _httpClient.PostAsync(endpoint, content);
            await response.HandleOpenZaakErrorsAsync();
            return await response.Content.ReadFromJsonAsync<OzZaak>()!
                ?? throw new SerializationException("Unexpected null response"); ;
        }

        /// <summary>
        /// Creates a new resultaat for a zaak in OpenZaak
        /// </summary>
        /// <param name="request">The resultaat creation request</param>
        /// <returns>The created resultaat</returns>
        /// <exception cref="HttpRequestException">Thrown when OpenZaak returns validation errors or other HTTP errors</exception>
        public async Task<OzResultaat> CreateResultaat(CreateOzResultaatRequest request)
        {
            var endpoint = "zaken/api/v1/resultaten";

            using var response = await _httpClient.PostAsJsonAsync(endpoint, request);
            await response.HandleOpenZaakErrorsAsync();
            return await response.Content.ReadFromJsonAsync<OzResultaat>()
                ?? throw new SerializationException("Unexpected null response");
        }

        /// <summary>
        /// Creates a status for a zaak in OpenZaak.
        /// </summary>
        /// <param name="request">The status creation request</param>
        /// <returns>The created status</returns>
        /// <exception cref="HttpRequestException">Thrown when OpenZaak returns validation errors or other HTTP errors</exception>
        public async Task<OzStatus> CreateStatus(CreateOzStatusRequest request)
        {
            var endpoint = "zaken/api/v1/statussen";

            using var content = JsonContent.Create(request);

            using var response = await _httpClient.PostAsync(endpoint, content);
            await response.HandleOpenZaakErrorsAsync();
            return await response.Content.ReadFromJsonAsync<OzStatus>()
                ?? throw new SerializationException("Unexpected null response");
        }

        /// <summary>
        /// Creates a besluit for a zaak in OpenZaak.
        /// </summary>
        /// <param name="request">The besluit creation request</param>
        /// <returns>The created besluit</returns>
        /// <exception cref="HttpRequestException">Thrown when OpenZaak returns validation errors or other HTTP errors</exception>
        public async Task<OzBesluit> CreateBesluit(CreateOzBesluitRequest request)
        {
            var endpoint = "besluiten/api/v1/besluiten";

            using var response = await _httpClient.PostAsJsonAsync(endpoint, request);
            await response.HandleOpenZaakErrorsAsync();
            return await response.Content.ReadFromJsonAsync<OzBesluit>()
                ?? throw new SerializationException("Unexpected null response");
        }

        public async Task<OzDocument> CreateDocument(OzDocument document)
        {
            using var response = await _httpClient.PostAsJsonAsync("documenten/api/v1/enkelvoudiginformatieobjecten", document);
            await response.HandleOpenZaakErrorsAsync();
            return await response.Content.ReadFromJsonAsync<OzDocument>()
                ?? throw new SerializationException("Unexpected null response");
        }

        public async Task<OzDocument> UpdateDocument(Guid documentGuid, OzDocument document)
        {
            var url = $"documenten/api/v1/enkelvoudiginformatieobjecten/{documentGuid}";
            using var response = await _httpClient.PutAsJsonAsync(url, document);
            await response.HandleOpenZaakErrorsAsync();
            return await response.Content.ReadFromJsonAsync<OzDocument>()
                ?? throw new SerializationException("Unexpected null response");
        }

        public async Task<OzDocument?> GetDocument(Guid id)
        {
            var url = $"documenten/api/v1/enkelvoudiginformatieobjecten/{id}";
            using var response = await _httpClient.GetAsync(url);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            await response.HandleOpenZaakErrorsAsync();
            return await response.Content.ReadFromJsonAsync<OzDocument>()
                ?? throw new SerializationException("Unexpected null response");
        }


        public async Task<string> LockDocument(Guid id, CancellationToken token)
        {
            var url = $"documenten/api/v1/enkelvoudiginformatieobjecten/{id}/lock";
            using var response = await _httpClient.PostAsJsonAsync(url, new JsonObject(), cancellationToken: token);
            await response.HandleOpenZaakErrorsAsync(token: token);

            var lockResponse = await response.Content.ReadFromJsonAsync<JsonObject>(cancellationToken: token)
                ?? throw new SerializationException("Unexpected null response from lock endpoint");

            return lockResponse["lock"]?.GetValue<string>()
                ?? throw new SerializationException("Lock token not found in response");
        }

        public async Task UnlockDocument(Guid id, string? lockToken, CancellationToken token)
        {
            var url = $"documenten/api/v1/enkelvoudiginformatieobjecten/{id}/unlock";

            using var response = await _httpClient.PostAsJsonAsync(url, new JsonObject { ["lock"] = lockToken }, cancellationToken: token);
            await response.HandleOpenZaakErrorsAsync(token: token);
        }

        public async Task KoppelDocument(OzZaak zaak, OzDocument document, CancellationToken token)
        {
            using var response = await _httpClient.PostAsJsonAsync("zaken/api/v1/zaakinformatieobjecten", new JsonObject
            {
                ["informatieobject"] = document.Url,
                ["zaak"] = zaak.Url.ToString(),
            }, cancellationToken: token);
            await response.HandleOpenZaakErrorsAsync(token: token);
        }

        public async Task<List<Uri>> GetInformatieobjecttypenUrlsForZaaktype(Uri zaaktypeUri)
        {
            var endpoint = "catalogi/api/v1/zaaktype-informatieobjecttypen";
            var result = await GetAllPagedData<JsonObject>(endpoint, $"zaaktype={zaaktypeUri}");
            return result.Results?.Select(x => x?["informatieobjecttype"]?.GetValue<string>()).OfType<string>().Select(url => new Uri(url)).ToList() ?? [];
        }

        public async Task<List<OzInformatieobjecttype>> GetInformatieobjecttypenForZaaktype(Uri zaaktypeUri)
        {
            var informatieobjecttypenUrls = await GetInformatieobjecttypenUrlsForZaaktype(zaaktypeUri);

            if (informatieobjecttypenUrls.Count == 0)
            {
                return [];
            }

            var informatieobjecttypen = new List<OzInformatieobjecttype>();
            foreach (var url in informatieobjecttypenUrls)
            {
                var response = await _httpClient.GetAsync(url);

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    continue;
                }

                await response.HandleOpenZaakErrorsAsync();

                var informatieobjecttype = await response.Content.ReadFromJsonAsync<OzInformatieobjecttype>();
                if (informatieobjecttype != null)
                {
                    informatieobjecttypen.Add(informatieobjecttype);
                }
            }

            return informatieobjecttypen;
        }

        public async Task UploadBestand(OzDocument document, Stream inputStream, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(document.Bestandsdelen);
            ArgumentException.ThrowIfNullOrWhiteSpace(document.Lock);
            ArgumentException.ThrowIfNullOrWhiteSpace(document.Bestandsnaam);

            foreach (var bestandsDeel in document.Bestandsdelen.OrderBy(x => x.Volgnummer))
            {
                ArgumentNullException.ThrowIfNull(bestandsDeel.Omvang);
                var omvang = bestandsDeel.Omvang.Value;

                using var streamContent = new PushStreamContent(
                    (output) => inputStream.CopyBytesToAsync(output, omvang, token),
                    omvang);

                using var lockContent = new StringContent(document.Lock);

                using var multipart = new MultipartFormDataContent
                {
                    { streamContent, "inhoud", document.Bestandsnaam },
                    { lockContent, "lock" }
                };

                using var response = await _httpClient.PutAsync(bestandsDeel.Url, multipart, token);
                await response.HandleOpenZaakErrorsAsync(token);
            }
        }

        protected override int GetDefaultStartingPage()
        {
            return DefaultStartingPage;
        }

        public async Task CreateRol(OzCreateRolRequest request, CancellationToken token = default)
        {
            using var response = await _httpClient.PostAsJsonAsync("zaken/api/v1/rollen", request, token);
            await response.HandleOpenZaakErrorsAsync(token);
        }

        public async Task CreateZaakeigenschap(Guid zaakId, CreateOzZaakeigenschapRequest request, CancellationToken token = default)
        {
            using var response = await _httpClient.PostAsJsonAsync($"zaken/api/v1/zaken/{zaakId}/zaakeigenschappen", request, token);
            await response.HandleOpenZaakErrorsAsync(token);
        }

        private class PushStreamContent(Func<Stream, Task> handler, long length = 0) : HttpContent
        {
            private readonly long _length = length;

            protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => handler(stream);

            protected override bool TryComputeLength(out long length)
            {
                length = _length;
                return length >= 0;
            }
        }
    }

}
