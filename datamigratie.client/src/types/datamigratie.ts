// Shared types for the Datamigratie application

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
