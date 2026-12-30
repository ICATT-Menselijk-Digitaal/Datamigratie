# Changelog

## Unreleased

- [Selectielijst / Grondslag](https://dimpact.atlassian.net/browse/DATA-247)
- [OpenTelemetry metrics naar Application Insights](https://dimpact.atlassian.net/browse/DATA-249)
- [Mark zaken with zaakspecifieke autorisatie (zaakeigenschap `ZAAK_GEAUTORISEERD`) and show a list of the authorized employees per migration](https://github.com/ICATT-Menselijk-Digitaal/Datamigratie/issues/246)

### Let op: zaakeigenschap ZAAK_GEAUTORISEERD
Het OpenZaak-zaaktype moet de zaakeigenschap `ZAAK_GEAUTORISEERD` hebben voordat het gemigreerd kan worden. Zonder deze eigenschap kan de migratie niet worden gestart. Zie de migratie handleiding.

### Let op: zaaktypen opnieuw koppelen en mappen
Zaaktypen worden nu gemapt per versie van het Open Zaak zaaktype, één per selectielijstjaar. De bestaande zaaktypekoppelingen en hun mappings (statussen, resultaten, rollen, documenttypen, besluittypen, PDF-informatieobjecttype, vertrouwelijkheid en publicatieniveau) worden bij de update verwijderd. Koppel en map de zaaktypen na de update opnieuw. De RSIN, de documentstatus mappings en de migratiegeschiedenis blijven bewaard.

## v0.3.0

### Helm chart improvements
- Support configurable initContainer image for wait-for containers in both API deployment and migrations job (enables ACR compatibility for restricted registry environments)
- Add nodeSelector support to migrations job for custom node scheduling

## v0.2.1
- Bugfix in helm chart: waiting for the migrations job did not work correctly

## v0.2.0

- [Safely delete zaken](https://dimpact.atlassian.net/browse/DATA-698)
- [Migrate additional document property](https://dimpact.atlassian.net/browse/DATA-272)
- [Implement UI changes](https://dimpact.atlassian.net/browse/DATA-256)
- [Fix 1 hour maximum for migrations (JWT token related)](https://dimpact.atlassian.net/browse/DATA-194)
- [Allow full re-run of a migration](https://dimpact.atlassian.net/browse/DATA-255)
- [Enable performance testing using large data volumes](https://dimpact.atlassian.net/browse/DATA-253)
- [Allow partial re-run of migration](https://dimpact.atlassian.net/browse/DATA-297)
- [(QoL) Auto fill all zaaktype mappings with UI button](https://dimpact.atlassian.net/browse/DATA-407)
- [Enable single zaak migration from Zaaktype page](https://dimpact.atlassian.net/browse/DATA-265)
- [Configuration of Roltype per Zaaktype](https://dimpact.atlassian.net/browse/DATA-331)
- [Extend PDF content: un-mapped properties](https://dimpact.atlassian.net/browse/DATA-386)
- [Migrate Behandelaar (Rollen-related)](https://dimpact.atlassian.net/browse/DATA-332)
- [Migrate previously ignored properties](https://dimpact.atlassian.net/browse/DATA-251)
- [UI changes: starting a migration](https://dimpact.atlassian.net/browse/DATA-408)
- [Migrate Betrokkenen (Rollen-related)](https://dimpact.atlassian.net/browse/DATA-333)
- [Migrate Initiator (Rollen-related)](https://dimpact.atlassian.net/browse/DATA-167)
- [Automatic refresh of migration status](https://dimpact.atlassian.net/browse/DATA-403)
- [Limit error message size](https://dimpact.atlassian.net/browse/DATA-339)
- [Parallel zaak migration](https://dimpact.atlassian.net/browse/DATA-617)
- [Make error message expandable in UI](https://dimpact.atlassian.net/browse/DATA-379)
- [Un-migrate geolocatie](https://dimpact.atlassian.net/browse/DATA-511)
- [Migrate previously ignored properties](https://dimpact.atlassian.net/browse/DATA-252)

## v0.1.0

- [Make linking of a Zaaktype less error-prone](https://dimpact.atlassian.net/browse/DATA-89)
- [Fill and migrate required meta-data for generated PDF](https://dimpact.atlassian.net/browse/DATA-163)
- [Validate zaaknummer length per Zaaktype before migration](https://dimpact.atlassian.net/browse/DATA-92)
- [Global mapping & migration of Documentstatussen](https://dimpact.atlassian.net/browse/DATA-195)
- [Mapping & migration Vertrouwelijkheid per Zaaktype](https://dimpact.atlassian.net/browse/DATA-181)
- [Migrate Besluit of Zaak](https://dimpact.atlassian.net/browse/DATA-192)
- [Migrate RSIN](https://dimpact.atlassian.net/browse/DATA-162)
- [Besluittypen mappings should be per-zaaktype & and remove active filter](https://dimpact.atlassian.net/browse/DATA-334)
- [Migrate simple Zaak properties](https://dimpact.atlassian.net/browse/DATA-254)
- [Documenttype in Besluit is not present in Zaaktype](https://dimpact.atlassian.net/browse/DATA-328)
- [Configuration of 'Besluittype' per Zaaktype](https://dimpact.atlassian.net/browse/DATA-191)
- [Mapping & migration Document properties per Zaaktype](https://dimpact.atlassian.net/browse/DATA-111)
- [Looping through all pages from API responses from OpenZaak is broken](https://dimpact.atlassian.net/browse/DATA-227)
- [Migrate Status of Zaak](https://dimpact.atlassian.net/browse/DATA-132)
- [Configure Resultaat mapping per Zaaktype](https://dimpact.atlassian.net/browse/DATA-18)
- [Configure Status mapping per Zaaktype](https://dimpact.atlassian.net/browse/DATA-107)

## v0.0.1

- [Migratiemanagement: Zaaktype selecteren uit DET](https://dimpact.atlassian.net/browse/DATA-21)
- [Migratiemanagement: Zaaktype mappings beheren](https://dimpact.atlassian.net/browse/DATA-20)
- [Migratiemanagement: Zaak omschrijving meemigreren](https://dimpact.atlassian.net/browse/DATA-49)
- [Controleer of een zaak al bestaat](https://dimpact.atlassian.net/browse/DATA-48)
- [Migratiemanagment: Migratieproces starten](https://dimpact.atlassian.net/browse/DATA-22)
- [Aanmaken zaak in OpenZaak](https://dimpact.atlassian.net/browse/DATA-47)
- [Authentication and Authorization (OIDC connection)](https://dimpact.atlassian.net/browse/DATA-103)
- [Migrate attachments from e-Suite to OpenZaak)](https://dimpact.atlassian.net/browse/DATA-96)
- [Migrate all versions of a Document from the e-Suite to OpenZaak](https://dimpact.atlassian.net/browse/DATA-119)
- [Store e-Suite data as document in OpenZaak](https://dimpact.atlassian.net/browse/DATA-102)
- [Migration of non-configurable additional Document properties from the e-Suite to OpenZaak)](https://dimpact.atlassian.net/browse/DATA-112)
- [Global configuration of RSIN](https://dimpact.atlassian.net/browse/DATA-139)
- [Migration log overview migration-level](https://dimpact.atlassian.net/browse/DATA-17)
