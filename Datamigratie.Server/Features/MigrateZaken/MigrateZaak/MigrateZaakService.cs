using System.Diagnostics;
using System.Diagnostics.Metrics;
using Datamigratie.Common.Helpers;
using Datamigratie.Common.Services.Det;
using Datamigratie.Common.Services.Det.Models;
using Datamigratie.Common.Services.OpenZaak;
using Datamigratie.Common.Services.OpenZaak.Models;
using Datamigratie.Server.Features.MigrateZaken.MigrateZaak.Grondslag;
using Datamigratie.Server.Features.MigrateZaken.MigrateZaak.Mappers;
using Datamigratie.Server.Features.MigrateZaken.MigrateZaak.Models;
using Datamigratie.Server.Features.MigrateZaken.MigrateZaak.Pdf;
using Polly.CircuitBreaker;

namespace Datamigratie.Server.Features.MigrateZaken.MigrateZaak
{
    public interface IMigrateZaakService
    {
        /// <param name="versies">The mappers per zaaktype version; the zaak is migrated with the version of its selectielijst year</param>
        /// <param name="run">The migration run the zaak is part of; null outside a run</param>
        public Task<MigrateZaakResult> MigrateZaak(string zaaknummer, IReadOnlyList<ZaaktypeVersieMappers> versies, MigrationRun? run = null, CancellationToken token = default);
    }

    public class MigrateZaakService(
        IOpenZaakApiClient openZaakApiClient,
        IDetApiClient detClient,
        IZaakgegevensPdfGenerator pdfGenerator,
        ILogger<MigrateZaakService> logger) : IMigrateZaakService
    {
        private static readonly ActivitySource ActivitySource = MigrationTelemetry.ActivitySource;
        private static readonly Meter Meter = MigrationTelemetry.Meter;

        // End-to-end duration of a single zaak migration, tagged result=succeeded|failed and the migration run
        private static readonly Histogram<double> ZaakDurationHistogram =
            Meter.CreateHistogram<double>("migration.zaak.duration", "ms", "End-to-end duration of migrating a single zaak");

        // Size of each migrated document version; the counter gives the throughput in bytes per second
        private static readonly Histogram<long> DocumentBytesHistogram =
            Meter.CreateHistogram<long>("migration.document.bytes", "By", "Size of a migrated document version");

        private static readonly Counter<long> DocumentBytesTransferredCounter =
            Meter.CreateCounter<long>("migration.document.bytes.transferred", "By", "Total size of the migrated document versions");

        // Number of documents and total versions per zaak — context for duration outliers
        private static readonly Histogram<int> ZaakDocumentCountHistogram =
            Meter.CreateHistogram<int>("migration.zaak.document.count", "{document}", "Number of documents per zaak");

        private static readonly Histogram<int> ZaakDocumentVersionCountHistogram =
            Meter.CreateHistogram<int>("migration.zaak.document.version.count", "{version}", "Total document versions per zaak");

        private readonly IOpenZaakApiClient _openZaakApiClient = openZaakApiClient;

        public async Task<MigrateZaakResult> MigrateZaak(string zaaknummer, IReadOnlyList<ZaaktypeVersieMappers> versies, MigrationRun? run = null, CancellationToken token = default)
        {
            // Every zaak gets its own trace, grouped per run by migration.id: one trace with all zaken of a run is too big to view.
            // Clearing the current activity only affects this method; the caller keeps its own.
            Activity.Current = null;
            var migrationId = run?.Id;

            using var activity = ActivitySource.StartActivity("MigrateZaak");
            activity?.SetTag("zaak.identificatie", zaaknummer);
            activity?.SetTag("migration.id", migrationId);
            activity?.SetTag("migration.concurrency", run?.Concurrency);
            var startTime = Stopwatch.GetTimestamp();

            DetZaak detZaak;
            OzZaak createdZaak;

            try
            {
                detZaak = await MigrationTelemetry.TraceStepAsync("FetchZaakFromDet", () => FetchZaakFromDetAsync(zaaknummer));
            }
            catch (Exception ex)
            {
                return HandleException(activity, zaaknummer, "De zaak kon niet worden opgehaald uit het bronsysteem.", ex, startTime, migrationId);
            }

            ZaaktypeVersieMappers versie;

            try
            {
                versie = SelectVersie(detZaak, versies);
            }
            catch (GrondslagException ex)
            {
                return HandleException(activity, zaaknummer, ex.Message, ex, startTime, migrationId);
            }

            var mapping = versie.Mappers;

            try
            {
                var zaakRequest = mapping.ZaakMapper.Map(detZaak);

                // Check if zaken with the same identificatie already exist in OpenZaak and delete all matches to allow re-run
                var existingZaken = await _openZaakApiClient.GetZakenByIdentificatie(detZaak.FunctioneleIdentificatie);
                foreach (var existingZaak in existingZaken)
                {
                    // only delete if the existing zaak contains all kenmerken from the new request
                    if (existingZaak.Kenmerken != null
                        && zaakRequest.Kenmerken != null
                        && zaakRequest.Kenmerken.All(a => existingZaak.Kenmerken.Any(b => a.Kenmerk == b.Kenmerk && a.Bron == b.Bron)))
                    {
                        await MigrationTelemetry.TraceStepAsync("DeleteExistingZaak", () => DeleteExistingZaakAndRelatedObjectsAsync(existingZaak, token));
                    }
                }

                createdZaak = await MigrationTelemetry.TraceStepAsync("CreateZaak", () => _openZaakApiClient.CreateZaak(zaakRequest));

                var resultaatRequest = detZaak.Resultaat == null
                    ? null
                    : mapping.ResultaatMapper.Map(detZaak.Resultaat, createdZaak.Url);

                var statusRequest = detZaak.ZaakStatus == null
                    ? null
                    : mapping.StatusMapper.Map(detZaak.ZaakStatus, detZaak, createdZaak.Url);

                var pdfRequest = mapping.PdfMapper.Map(detZaak);

                var documentRequests = detZaak.Documenten?
                    .Select(mapping.DocumentMapper.Map)
                    .ToList() ?? [];

                var besluitRequests = detZaak.Besluiten?
                    .Select(x => mapping.BesluitMapper.Map(x, createdZaak.Url))
                    .ToList() ?? [];

                var rolRequests = mapping.RolMapper.MapRoles(detZaak, createdZaak.Url).ToList();

                // Create resultaat for the zaak based on resultaat mapping (must be run before status)
                await CreateResultaatAsync(resultaatRequest, token);

                // Create status for the zaak based on status mapping
                await ExecuteStatusPlanAsync(statusRequest, token);

                // Generate and upload the zaakgegevens PDF
                await MigrationTelemetry.TraceStepAsync("UploadZaakgegevensPdf", () => ExecutePdfPlanAsync(pdfRequest, detZaak, createdZaak, token));

                // Migrate all documents with their versions
                await MigrationTelemetry.TraceStepAsync("MigrateDocuments", () => SaveDocumentsAsync(documentRequests, createdZaak, token));

                // Migrate all besluiten for the zaak
                await MigrationTelemetry.TraceStepAsync("MigrateBesluiten", () => SaveBesluitenAsync(besluitRequests, createdZaak, token));

                // Migrate rollen (e.g. Behandelaar) to OpenZaak
                await MigrationTelemetry.TraceStepAsync("MigrateRollen", () => ExecuteRolPlansAsync(rolRequests, createdZaak, token));

                // Mark zaken with zaakspecifieke autorisatie so ZAC shields them
                await ExecuteZaakGeautoriseerdPlanAsync(detZaak, createdZaak, versie, token);

            }
            catch (Exception ex)
            {
                return HandleException(activity, zaaknummer, "De zaak kon niet worden aangemaakt in het doelsysteem.", ex, startTime, migrationId, versie);
            }

            try
            {
                await MigrationTelemetry.TraceStepAsync("SetZaakGemigreerd", () => detClient.SetZaakGemigreerd(detZaak.FunctioneleIdentificatie, true));
            }
            catch (Exception ex)
            {
                return HandleException(activity, zaaknummer, "De zaak is aangemaakt in het doelsysteem, maar het bijwerken van de migratiestatus in het bronsysteem is mislukt.", ex, startTime, migrationId, versie);
            }

            var elapsed = Stopwatch.GetElapsedTime(startTime);

            var documentCount = detZaak.Documenten?.Count ?? 0;
            var versionCount = detZaak.Documenten?.Sum(d => d.DocumentVersies.Count) ?? 0;
            var besluitCount = detZaak.Besluiten?.Count ?? 0;

            ZaakDurationHistogram.Record(elapsed.TotalMilliseconds, new TagList { { "result", "succeeded" }, { "migration.id", migrationId } });
            ZaakDocumentCountHistogram.Record(documentCount, new TagList { { "has_documents", documentCount > 0 } });
            ZaakDocumentVersionCountHistogram.Record(versionCount, new TagList { { "has_documents", documentCount > 0 } });

            activity?.SetTag("zaak.result", "succeeded");
            activity?.SetTag("zaak.duration_ms", elapsed.TotalMilliseconds);
            activity?.SetTag("zaak.document.count", documentCount);
            activity?.SetTag("zaak.document.version.count", versionCount);
            activity?.SetTag("zaak.besluit.count", besluitCount);

            return MigrateZaakResult.Success(createdZaak.Identificatie, "De zaak is aangemaakt in het doelsysteem", versie, detZaak.GeautoriseerdVoorMedewerkers, detZaak.GeautoriseerdeMedewerkers);
        }

        /// <summary>
        /// Picks the zaaktype version of the selectielijst year in the selectielijst item of the zaak,
        /// and checks that the item matches the procestype and the selectielijstklasse of that version.
        /// </summary>
        /// <exception cref="GrondslagException">The selectielijst item can't be read, there is no version for its year, or it doesn't match the version</exception>
        private static ZaaktypeVersieMappers SelectVersie(DetZaak detZaak, IReadOnlyList<ZaaktypeVersieMappers> versies)
        {
            var selectielijstItemNaam = detZaak.ArchiveerGegevens?.SelectielijstItemNaam;
            var item = SelectielijstItemParser.Parse(selectielijstItemNaam);

            var versie = versies.FirstOrDefault(v => v.SelectielijstJaar == item.Jaar)
                ?? throw new GrondslagException(
                    $"Selectielijstitem '{selectielijstItemNaam}': het OpenZaak-zaaktype heeft geen versie voor selectielijstjaar {item.Jaar}.");

            CheckGrondslag(detZaak, selectielijstItemNaam!, item, versie.Grondslag);

            return versie;
        }

        /// <summary>
        /// OpenZaak derives the archive data of a zaak from the selectielijstklasse of its resultaattype,
        /// so the mapped resultaattype must have the selectielijstklasse of the selectielijst item.
        /// </summary>
        private static void CheckGrondslag(DetZaak detZaak, string selectielijstItemNaam, SelectielijstItem item, SelectielijstGrondslag grondslag)
        {
            if (item.Domein != grondslag.ProcestypeNummer)
            {
                throw new GrondslagException(
                    $"Selectielijstitem '{selectielijstItemNaam}': domein {item.Domein} past niet bij procestype {grondslag.ProcestypeNummer} van het OpenZaak-zaaktype voor selectielijstjaar {item.Jaar}.");
            }

            // only closed zaken are migrated, so a zaak without resultaat is an error in the source data
            if (detZaak.Resultaat == null)
            {
                throw new GrondslagException(
                    $"Selectielijstitem '{selectielijstItemNaam}': de zaak heeft geen resultaat, dus de selectielijstklasse kan niet worden gecontroleerd.");
            }

            if (!grondslag.SelectielijstklassePerDetResultaat.TryGetValue(detZaak.Resultaat.Naam, out var selectielijstklasse))
            {
                throw new GrondslagException(
                    $"Selectielijstitem '{selectielijstItemNaam}': resultaat '{detZaak.Resultaat.Naam}' is niet gemapt op een OpenZaak-resultaattype voor selectielijstjaar {item.Jaar}.");
            }

            if (selectielijstklasse != item.Nummer)
            {
                throw new GrondslagException(
                    $"Selectielijstitem '{selectielijstItemNaam}': resultaat '{detZaak.Resultaat.Naam}' is gemapt op een resultaattype met selectielijstklasse {selectielijstklasse} in plaats van {item.Nummer} (selectielijstjaar {item.Jaar}).");
            }
        }

        /// <param name="versie">The zaaktype version the zaak was migrated with; null when the zaak failed before a version was chosen</param>
        /// <param name="migrationId">The migration run the zaak is part of; null outside a run</param>
        private static MigrateZaakResult HandleException(Activity? activity, string zaaknummer, string message, Exception exception, long startTime, int? migrationId, ZaaktypeVersieMappers? versie = null)
        {
            var elapsed = Stopwatch.GetElapsedTime(startTime);
            ZaakDurationHistogram.Record(elapsed.TotalMilliseconds, new TagList { { "result", "failed" }, { "migration.id", migrationId } });
            activity?.SetTag("zaak.result", "failed");
            activity?.SetTag("zaak.duration_ms", elapsed.TotalMilliseconds);
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            activity?.AddException(exception);
            var unwrappedExceptions = UnwrapExceptions(exception).ToList();
            var exceptionMessages = unwrappedExceptions
                .Select(ex => $"{ex.GetType().Name}: {ex.Message}")
                .Distinct();
            var details = string.Join("\n | ", exceptionMessages);
            var statusCode = unwrappedExceptions.OfType<HttpRequestException>().Select(x => x.StatusCode).FirstOrDefault(x => x != null);
            return MigrateZaakResult.Failed(zaaknummer, message, details, (int?)statusCode, exception is BrokenCircuitException, versie);
        }

        /// <summary>
        /// Enumerates the specified exception and all inner exceptions, including those contained within any
        /// AggregateException instances.
        /// </summary>
        /// <remarks>This method recursively traverses inner exceptions, flattening AggregateException instances
        /// to ensure all contained exceptions are included in the result.</remarks>
        /// <param name="ex">The exception to unwrap. This can be an AggregateException or any exception with inner exceptions.</param>
        /// <returns>An enumerable collection of Exception objects, including the original exception and all nested inner exceptions.</returns>
        private static IEnumerable<Exception> UnwrapExceptions(Exception ex)
        {
            yield return ex;
            if (ex is AggregateException aggEx)
            {
                foreach (var innerEx in aggEx.Flatten().InnerExceptions)
                {
                    foreach (var unwrapped in UnwrapExceptions(innerEx))
                    {
                        yield return unwrapped;
                    }
                }
            }
            else if (ex.InnerException != null)
            {
                foreach (var unwrapped in UnwrapExceptions(ex.InnerException))
                {
                    yield return unwrapped;
                }
            }
        }

        private async Task CreateAndLinkDocumentAsync(
            OzDocument ozDocument,
            OzZaak zaak,
            Func<OzDocument, CancellationToken, Task> uploadContentAction,
            CancellationToken token)
        {
            var savedDocument = await _openZaakApiClient.CreateDocument(ozDocument);

            try
            {
                await _openZaakApiClient.KoppelDocument(zaak, savedDocument, token);
                await uploadContentAction(savedDocument, token);
            }
            catch
            {
                // If the document was created but failed while linking it to the zaak and/or uploading its content,
                // we should delete the document to avoid orphan documents or incomplete state in OpenZaak.
                // We swallow any errors during deletion to not mask the original exception that caused the linking and/or upload to fail, but we log it just in case.
                // to delete the document we first need to unlock it
                await TryUnlockDocumentIgnoringErrorsAsync(savedDocument.Id, savedDocument.Lock, token);
                await TryDeleteDocumentIgnoringErrorsAsync(savedDocument.Id);
                throw;
            }

            await _openZaakApiClient.UnlockDocument(savedDocument.Id, savedDocument.Lock, token);
        }

        private async Task UpdateDocumentVersionAsync(Guid documentId, OzDocument ozDocument, long documentInhoudId, CancellationToken token)
        {
            var lockToken = await _openZaakApiClient.LockDocument(documentId, token);

            try
            {
                ozDocument.Lock = lockToken;

                // update document to create new version
                await _openZaakApiClient.UpdateDocument(documentId, ozDocument);

                // after an update the document contains outdated bestandsdelen information.
                // we need to GET a document again in order to get the latest bestandsdelen
                var refreshedDocument = await _openZaakApiClient.GetDocument(documentId)
                    ?? throw new InvalidDataException($"We cannot find the document with id {documentId} that was updated.");

                refreshedDocument.Lock = lockToken;

                await detClient.GetDocumentInhoudAsync(
                    documentInhoudId,
                    async (stream, ct) => await _openZaakApiClient.UploadBestand(refreshedDocument, stream, ct),
                    token);
            }
            catch
            {
                await TryUnlockDocumentIgnoringErrorsAsync(documentId, lockToken, token);
                throw;
            }
            await _openZaakApiClient.UnlockDocument(documentId, lockToken, token);
        }

        private async Task TryDeleteDocumentIgnoringErrorsAsync(Guid documentId)
        {
            try
            {
                await _openZaakApiClient.DeleteDocument(documentId);
            }
            catch (Exception ex)
            {
                // Swallow delete failures so the original exception propagates that triggered this delete attempt
                logger.LogError(ex, "Failed to delete document {DocumentId} after an error. The document may remain in OpenZaak.", documentId);
            }
        }

        private async Task TryUnlockDocumentIgnoringErrorsAsync(Guid documentId, string? lockToken, CancellationToken token)
        {
            try
            {
                await _openZaakApiClient.UnlockDocument(documentId, lockToken, token);
            }
            catch (Exception ex)
            {
                // Swallow unlock failures so the original exception propagates that triggered this unlock attempt
                logger.LogError(ex, "Failed to unlock document {DocumentId} after an error. The document may remain locked in OpenZaak.", documentId);
            }
        }

        private async Task ExecutePdfPlanAsync(OzDocument ozDocument, DetZaak detZaak, OzZaak createdZaak, CancellationToken token)
        {
            using var stream = new MemoryStream();
            await MigrationTelemetry.TraceStepAsync("GenerateZaakgegevensPdf", () =>
            {
                pdfGenerator.GenerateZaakgegevensPdf(detZaak, stream);
                return Task.CompletedTask;
            });

            // Create document with the actual PDF size
            ozDocument.Bestandsomvang = stream.Length;

            await CreateAndLinkDocumentAsync(
                ozDocument,
                createdZaak,
                async (savedDoc, ct) =>
                {
                    stream.Seek(0, SeekOrigin.Begin);
                    await _openZaakApiClient.UploadBestand(savedDoc, stream, ct);
                },
                token);
        }

        private async Task CreateResultaatAsync(CreateOzResultaatRequest? plan, CancellationToken token)
        {
            if (plan == null) return;

            await MigrationTelemetry.TraceStepAsync("MigrateResultaat", () => _openZaakApiClient.CreateResultaat(plan));
        }

        private async Task ExecuteStatusPlanAsync(CreateOzStatusRequest? plan, CancellationToken token)
        {
            if (plan == null) return;

            await MigrationTelemetry.TraceStepAsync("MigrateStatus", () => _openZaakApiClient.CreateStatus(plan));
        }

        private async Task ExecuteZaakGeautoriseerdPlanAsync(DetZaak detZaak, OzZaak createdZaak, ZaaktypeVersieMappers versie, CancellationToken token)
        {
            // only the flag decides; a list of usernames without the flag does not mark the zaak
            if (!detZaak.GeautoriseerdVoorMedewerkers) return;

            await MigrationTelemetry.TraceStepAsync("MigrateZaakGeautoriseerd", () => _openZaakApiClient.CreateZaakeigenschap(
                OzUrlToGuidConverter.ExtractUuidFromUrl(createdZaak.Url.ToString()),
                new CreateOzZaakeigenschapRequest
                {
                    Zaak = createdZaak.Url,
                    Eigenschap = versie.ZaakGeautoriseerdEigenschapUrl,
                    Waarde = ZaakGeautoriseerd.Waarde
                },
                token));
        }

        private async Task ExecuteRolPlansAsync(IReadOnlyCollection<OzCreateRolRequest> rollen, OzZaak createdZaak, CancellationToken token)
        {
            List<OzRoltype>? ozRoltypes = null;
            foreach (var rol in rollen)
            {
                try
                {
                    await _openZaakApiClient.CreateRol(rol, token);
                }
                catch (HttpRequestException ex) when (ex.Message.Contains("max-occurences", StringComparison.OrdinalIgnoreCase))
                {
                    ozRoltypes ??= await _openZaakApiClient.GetRoltypesForZaaktype(createdZaak.Zaaktype);
                    var rolTypeUrl = rol.Roltype.ToString();
                    var rolType = ozRoltypes.FirstOrDefault(rt => rt.Url == rolTypeUrl);
                    var omschrijving = rolType?.Omschrijving ?? "ONBEKEND";
                    var omschrijvingGeneriek = rolType?.OmschrijvingGeneriek ?? "ONBEKEND";
                    throw new InvalidOperationException(
                        $"De rol '{omschrijving}' kan niet worden aangemaakt omdat OpenZaak het maximale aantal exemplaren voor dit roltype '{omschrijvingGeneriek}' al heeft bereikt. " +
                        $"Pas de roltypemapping aan zodat het roltype '{omschrijvingGeneriek}' niet meer dan één keer wordt toegewezen aan dezelfde zaak.",
                        ex);
                }
            }
        }

        /// <summary>
        /// Migrates all besluiten for a zaak to OpenZaak.
        /// </summary>
        private async Task SaveBesluitenAsync(IReadOnlyList<CreateOzBesluitRequest> besluitPlans, OzZaak createdZaak, CancellationToken token)
        {
            if (besluitPlans.Count == 0) return;

            foreach (var ozBesluitRequest in besluitPlans)
            {
                try
                {
                    ozBesluitRequest.Zaak = createdZaak.Url;
                    await _openZaakApiClient.CreateBesluit(ozBesluitRequest);
                }
                catch (Exception ex)
                {
                    throw new Exception(
                        $"Migratie onderbroken: besluit '{ozBesluitRequest.Identificatie}' kon niet worden gemigreerd",
                        ex);
                }
            }
        }

        /// <summary>
        /// Migrates all documents with their versions in the correct order.
        /// First version is created, next versions update the same document (OpenZaak auto-increments version).
        /// </summary>
        private async Task SaveDocumentsAsync(List<DocumentVersions> documentPlans, OzZaak createdZaak, CancellationToken token)
        {
            Activity.Current?.SetTag("zaak.document_count", documentPlans.Count);

            foreach (var documentPlan in documentPlans)
            {
                OzDocument? mainDocument = null;

                for (var i = 0; i < documentPlan.Versions.Count; i++)
                {
                    var versionPlan = documentPlan.Versions[i];
                    var isFirstVersion = i == 0;
                    var bytes = versionPlan.Document.Bestandsomvang ?? 0;

                    // the content streams from DET straight into OpenZaak, so the transfer time is part of the upload call:
                    // the size tells a large document apart from a slow call
                    using var versionActivity = ActivitySource.StartActivity("MigrateDocumentVersion");
                    versionActivity?.SetTag("document.version", i + 1);
                    versionActivity?.SetTag("document.bytes", bytes);

                    try
                    {
                        if (isFirstVersion)
                        {
                            // create new document and link to zaak
                            OzDocument? capturedDocument = null;

                            await CreateAndLinkDocumentAsync(
                                versionPlan.Document,
                                createdZaak,
                                async (savedDoc, ct) =>
                                {
                                    capturedDocument = savedDoc;
                                    await detClient.GetDocumentInhoudAsync(
                                        versionPlan.DetInhoudId,
                                        async (stream, streamCt) => await _openZaakApiClient.UploadBestand(savedDoc, stream, streamCt),
                                        ct);
                                },
                                token);

                            mainDocument = capturedDocument;
                        }
                        else
                        {
                            // other versions: update existing document
                            if (mainDocument?.Id == null)
                            {
                                throw new InvalidOperationException("First document version must be created before updating");
                            }

                            await UpdateDocumentVersionAsync(mainDocument.Id, versionPlan.Document, versionPlan.DetInhoudId, token);
                        }

                        DocumentBytesHistogram.Record(bytes);
                        DocumentBytesTransferredCounter.Add(bytes);
                    }
                    catch (Exception ex)
                    {
                        versionActivity?.SetStatus(ActivityStatusCode.Error, ex.Message);
                        throw new Exception(
                            $"Migratie onderbroken: versie {i + 1} van document '{versionPlan.Document.Titel}' (bestand: {versionPlan.Document.Bestandsnaam}) kon niet worden gemigreerd",
                            ex);
                    }
                }
            }
        }

        private async Task<DetZaak> FetchZaakFromDetAsync(string zaaknummer)
        {
            logger.LogDebug("Fetching full details for zaak {Zaaknummer} from DET", zaaknummer);

            try
            {
                var zaak = await detClient.GetZaakByZaaknummer(zaaknummer);
                return zaak ?? throw new InvalidOperationException($"This zaaknumber '{zaaknummer}' is not found in the DET API");
            }
            catch (HttpRequestException ex)
            {
                throw new HttpRequestException($"Failed to fetch zaak from DET API", ex, ex.StatusCode);
            }
        }

        /// <summary>
        /// Deletes an existing zaak and all its related objects from OpenZaak.
        ///
        /// Note: The DELETE zaak endpoint automatically cascades and deletes:
        /// - All statussen (statuses)
        /// - The resultaat (result)
        /// - All zaakinformatieobjecten (document links)
        /// - All rollen, zaakobjecten, zaakeigenschappen, zaakkenmerken, klantcontacten
        ///
        /// We must manually delete:
        /// - Besluiten
        /// - The actual documents (enkelvoudiginformatieobjecten)
        /// </summary>
        private async Task DeleteExistingZaakAndRelatedObjectsAsync(OzZaak zaak, CancellationToken token)
        {
            var zaakInformatieobjecten = await _openZaakApiClient.GetZaakInformatieobjectenForZaak(zaak.Url);
            var besluiten = await _openZaakApiClient.GetBesluitenForZaak(zaak.Url);
            foreach (var besluit in besluiten)
            {
                var besluitId = OzUrlToGuidConverter.ExtractUuidFromUrl(besluit.Url.ToString());
                await _openZaakApiClient.DeleteBesluit(besluitId);
            }

            var zaakId = OzUrlToGuidConverter.ExtractUuidFromUrl(zaak.Url.ToString());
            await _openZaakApiClient.DeleteZaak(zaakId);

            // finally delete documents
            foreach (var zio in zaakInformatieobjecten)
            {
                if (string.IsNullOrEmpty(zio.Informatieobject))
                {
                    logger.LogWarning("Skipping document deletion: zaakinformatieobject linked to zaak {ZaakUrl} has a null/empty informatieobject URL (broken link in OpenZaak)", zaak.Url);
                    continue;
                }

                logger.LogInformation("Deleting document with url {DocumentUrl} linked to existing zaak {ZaakUrl}",
                    zio.Informatieobject, zaak.Url);
                var documentId = OzUrlToGuidConverter.ExtractUuidFromUrl(zio.Informatieobject);
                await _openZaakApiClient.DeleteDocument(documentId);
            }
        }
    }

    public class MigrateZaakResult
    {
        public bool IsSuccess { get; }
        public string? Message { get; }
        public string Zaaknummer { get; }
        public string? Details { get; }
        public int? Statuscode { get; }
        public bool CircuitOpen { get; }

        /// <summary>
        /// The selectielijst year of the zaaktype version the zaak was migrated with; null when no version was chosen.
        /// </summary>
        public int? SelectielijstJaar { get; }

        /// <summary>
        /// The OZ zaaktype version the zaak was migrated with; null when no version was chosen.
        /// </summary>
        public Guid? OzZaaktypeVersieId { get; }

        /// <summary>
        /// Whether the zaak has zaakspecifieke autorisatie in the e-Suite (and so got the zaakeigenschap in OpenZaak).
        /// </summary>
        public bool GeautoriseerdVoorMedewerkers { get; }

        /// <summary>
        /// The e-Suite usernames authorised for the zaak; empty when there are none.
        /// </summary>
        public IReadOnlyList<string> GeautoriseerdeMedewerkers { get; }

        private MigrateZaakResult(bool isSuccess, string zaaknummer, string? message = null, string? details = null, int? statuscode = null, bool circuitOpen = false, ZaaktypeVersieMappers? versie = null, bool geautoriseerdVoorMedewerkers = false, IReadOnlyList<string>? geautoriseerdeMedewerkers = null)
        {
            GeautoriseerdVoorMedewerkers = geautoriseerdVoorMedewerkers;
            GeautoriseerdeMedewerkers = geautoriseerdeMedewerkers ?? [];
            IsSuccess = isSuccess;
            Zaaknummer = zaaknummer;
            Message = message;
            Details = details;
            CircuitOpen = circuitOpen;
            Statuscode = statuscode;
            SelectielijstJaar = versie?.SelectielijstJaar;
            OzZaaktypeVersieId = versie?.OzZaaktypeVersieId;
        }
        public static MigrateZaakResult Success(string zaaknummer, string messsage, ZaaktypeVersieMappers? versie = null, bool geautoriseerdVoorMedewerkers = false, IReadOnlyList<string>? geautoriseerdeMedewerkers = null) => new(true, zaaknummer, messsage, versie: versie, geautoriseerdVoorMedewerkers: geautoriseerdVoorMedewerkers, geautoriseerdeMedewerkers: geautoriseerdeMedewerkers);
        public static MigrateZaakResult Failed(string zaaknummer, string messsage, string details, int? statuscode, bool circuitOpen = false, ZaaktypeVersieMappers? versie = null) => new(false, zaaknummer, messsage, details, statuscode, circuitOpen, versie);
    }


}
