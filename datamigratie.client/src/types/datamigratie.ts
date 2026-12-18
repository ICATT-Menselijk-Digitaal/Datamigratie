// Shared types for the Datamigratie application

import type { DETZaaktype } from "@/services/detService";
import type { OZZaaktype } from "@/services/ozService";

export type ZaaktypeOptionItem = {
  id: string;
  name: string;
};

/**
 * One version of the mapped OZ zaaktype; the newest published version per selectielijst year.
 * The per-version mappings are saved against its id.
 */
export type ZaaktypeVersie = {
  id: string;
  selectielijstJaar: number;
  ozZaaktypeVersieId: string;
};

export type ZaaktypeMapping = {
  id: string;
  detZaaktypeId: string;
  ozZaaktypeIdentificatie: string;
  ozCatalogusId: string;
  /** Ordered by selectielijst year */
  versies: ZaaktypeVersie[];
};

/** Body of creating or updating a zaaktype mapping: the OZ zaaktype is identified by identificatie and catalogus */
export type SaveZaaktypeMapping = {
  ozZaaktypeIdentificatie: string;
  ozCatalogusId: string;
};

/** A version of the mapped OZ zaaktype, with the OZ types of that version */
export type ZaaktypeVersieModel = {
  id: string;
  selectielijstJaar: number;
  ozZaaktype: OZZaaktype;
};

export type ZaaktypeMappingModel = {
  id: string;
  detZaaktype: DETZaaktype;
  /** One per selectielijst year, ordered by year */
  versies: ZaaktypeVersieModel[];
};

// The saved mappings of one zaaktype version, as the api/mappings/versies/{id}/... endpoints return them

export type StatusMapping = { detStatusNaam: string; ozStatustypeId: string };

export type ResultaattypeMapping = { detResultaattypeNaam: string; ozResultaattypeId: string };

export type BesluittypeMapping = { detBesluittypeNaam: string; ozBesluittypeId: string };

export type PublicatieNiveauMapping = {
  detPublicatieNiveau: string;
  ozVertrouwelijkheidaanduiding: string;
};

export type DocumenttypeMapping = {
  detDocumenttypeNaam: string;
  ozInformatieobjecttypeUrl: string;
};

export type VertrouwelijkheidMapping = {
  detVertrouwelijkheid: boolean;
  ozVertrouwelijkheidaanduiding: string;
};

export type RoltypeMapping = { detRol: string; alleenPdf: boolean; ozRoltypeUrl: string | null };

export type PdfInformatieobjecttypeMapping = { ozInformatieobjecttypeId: string };

export const MigrationStatus = Object.freeze({
  none: "None",
  inProgress: "InProgress"
});

export type MigrationStatus = (typeof MigrationStatus)[keyof typeof MigrationStatus];

export type Migration = {
  detZaaktypeId?: string;
  status: MigrationStatus;
};

export type StartMigration = {
  detZaaktypeId: string;
};

export type MigrationHistoryItem = {
  id: number;
  status: string;
  startedAt?: string;
  completedAt?: string;
  errorMessage?: string;
  totalRecords?: number;
  processedRecords: number;
  successfulRecords: number;
  failedRecords: number;
};

export type MigrationRecordItem = {
  id: number;
  detZaaknummer: string;
  ozZaaknummer?: string;
  isSuccessful: boolean;
  errorTitle?: string;
  errorDetails?: string;
  statusCode?: number;
  /** The selectielijst year of the zaaktype version the zaak was migrated with; empty when no version was chosen */
  selectielijstJaar?: number;
  /** The zaak has zaakspecifieke autorisatie in the e-Suite and got the zaakeigenschap ZAAK_GEAUTORISEERD */
  geautoriseerdVoorMedewerkers: boolean;
  /** The e-Suite usernames authorised for the zaak; empty when there are none */
  geautoriseerdeMedewerkers: string[];
  processedAt: string;
};

export type RsinConfiguration = {
  rsin?: string;
};

export type UpdateRsinConfiguration = {
  rsin?: string;
};

export type DocumentstatusMappingItem = {
  detDocumentstatus: string;
  ozDocumentstatus: string | null;
};

export type DocumentstatusMappingResponse = {
  detDocumentstatus: string;
  ozDocumentstatus: string;
};

export type SaveDocumentstatusMappingsRequest = {
  mappings: DocumentstatusMappingItem[];
};
