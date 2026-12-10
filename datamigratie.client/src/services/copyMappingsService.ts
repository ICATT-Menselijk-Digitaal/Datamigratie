import { get, post, swallow404 } from "@/utils/fetchWrapper";
import type { OZZaaktype } from "@/services/ozService";

/** A zaaktype version to copy mappings from or to */
export type CopyVersie = {
  id: string;
  selectielijstJaar: number;
  ozZaaktype: OZZaaktype;
};

/** A mapping that was not copied, because the target version has no matching OZ type */
export type SkippedMapping = {
  categorie: string;
  bron: string;
  reden: string;
};

export type CopyMappingsResult = {
  copied: number;
  skipped: SkippedMapping[];
};

type Translation = { value: string } | { reden: string };

/** Translates an OZ value of the source version to the matching OZ value of the target version */
type Translate = (
  value: string,
  bron: OZZaaktype,
  doel: OZZaaktype,
  doelJaar: number
) => Translation;

const normalize = (omschrijving: string) => omschrijving.trim().toLocaleLowerCase();

/**
 * OZ types (statustype, resultaattype, ...) differ per version, so they are matched on omschrijving.
 */
const byOmschrijving =
  (typen: (zaaktype: OZZaaktype) => { id: string; omschrijving: string }[]): Translate =>
  (value, bron, doel, doelJaar) => {
    const omschrijving = typen(bron).find((t) => t.id === value)?.omschrijving;
    if (omschrijving === undefined) {
      return { reden: "de huidige keuze bestaat niet meer in de bronversie" };
    }

    const matches = typen(doel).filter(
      (t) => normalize(t.omschrijving) === normalize(omschrijving)
    );
    if (matches.length === 0) {
      return { reden: `'${omschrijving}' bestaat niet in selectielijst ${doelJaar}` };
    }
    if (matches.length > 1) {
      return { reden: `'${omschrijving}' komt meer dan eens voor in selectielijst ${doelJaar}` };
    }
    return { value: matches[0].id };
  };

/**
 * Vertrouwelijkheidaanduidingen are fixed codes, the same in every version.
 */
const byCode =
  (opties: (zaaktype: OZZaaktype) => { id: string }[]): Translate =>
  (value, _bron, doel, doelJaar) =>
    opties(doel).some((o) => o.id === value)
      ? { value }
      : { reden: `'${value}' bestaat niet in selectielijst ${doelJaar}` };

/** A category of mappings that are saved as a list per zaaktype version */
type ListCategorie<T> = {
  naam: string;
  path: string;
  /** The e-Suite side of a mapping, unique within the category */
  bronKey: (mapping: T) => string;
  /** The OZ side of a mapping, null when it doesn't point to an OZ type */
  doelValue: (mapping: T) => string | null;
  withDoelValue: (mapping: T, value: string) => T;
  translate: Translate;
};

type StatusMapping = { detStatusNaam: string; ozStatustypeId: string };
type ResultaattypeMapping = { detResultaattypeNaam: string; ozResultaattypeId: string };
type BesluittypeMapping = { detBesluittypeNaam: string; ozBesluittypeId: string };
type PublicatieNiveauMapping = {
  detPublicatieNiveau: string;
  ozVertrouwelijkheidaanduiding: string;
};
type DocumenttypeMapping = { detDocumenttypeNaam: string; ozInformatieobjecttypeUrl: string };
type VertrouwelijkheidMapping = {
  detVertrouwelijkheid: boolean;
  ozVertrouwelijkheidaanduiding: string;
};
type RoltypeMapping = { detRol: string; alleenPdf: boolean; ozRoltypeUrl: string | null };

const statussen: ListCategorie<StatusMapping> = {
  naam: "Status",
  path: "statuses",
  bronKey: (m) => m.detStatusNaam,
  doelValue: (m) => m.ozStatustypeId,
  withDoelValue: (m, value) => ({ ...m, ozStatustypeId: value }),
  translate: byOmschrijving((z) =>
    (z.statustypes ?? []).map(({ uuid, omschrijving }) => ({ id: uuid, omschrijving }))
  )
};

const resultaattypen: ListCategorie<ResultaattypeMapping> = {
  naam: "Resultaattype",
  path: "resultaattypen",
  bronKey: (m) => m.detResultaattypeNaam,
  doelValue: (m) => m.ozResultaattypeId,
  withDoelValue: (m, value) => ({ ...m, ozResultaattypeId: value }),
  translate: byOmschrijving((z) => z.resultaattypen ?? [])
};

const besluittypen: ListCategorie<BesluittypeMapping> = {
  naam: "Besluittype",
  path: "besluittypen",
  bronKey: (m) => m.detBesluittypeNaam,
  doelValue: (m) => m.ozBesluittypeId,
  withDoelValue: (m, value) => ({ ...m, ozBesluittypeId: value }),
  translate: byOmschrijving((z) => z.besluittypen ?? [])
};

const publicatieNiveaus: ListCategorie<PublicatieNiveauMapping> = {
  naam: "Publicatieniveau",
  path: "publicatieniveaus",
  bronKey: (m) => m.detPublicatieNiveau,
  doelValue: (m) => m.ozVertrouwelijkheidaanduiding,
  withDoelValue: (m, value) => ({ ...m, ozVertrouwelijkheidaanduiding: value }),
  translate: byCode((z) => z.ozDocumentVertrouwelijkheidaanduidingen ?? [])
};

const documenttypen: ListCategorie<DocumenttypeMapping> = {
  naam: "Documenttype",
  path: "documenttypen",
  bronKey: (m) => m.detDocumenttypeNaam,
  doelValue: (m) => m.ozInformatieobjecttypeUrl,
  withDoelValue: (m, value) => ({ ...m, ozInformatieobjecttypeUrl: value }),
  translate: byOmschrijving((z) =>
    (z.informatieobjecttypen ?? []).map(({ url, omschrijving }) => ({ id: url, omschrijving }))
  )
};

const vertrouwelijkheid: ListCategorie<VertrouwelijkheidMapping> = {
  naam: "Vertrouwelijkheid",
  path: "vertrouwelijkheid",
  bronKey: (m) => (m.detVertrouwelijkheid ? "Vertrouwelijk" : "Niet vertrouwelijk"),
  doelValue: (m) => m.ozVertrouwelijkheidaanduiding,
  withDoelValue: (m, value) => ({ ...m, ozVertrouwelijkheidaanduiding: value }),
  translate: byCode((z) => z.ozZaakVertrouwelijkheidaanduidingen ?? [])
};

const roltypen: ListCategorie<RoltypeMapping> = {
  naam: "Roltype",
  path: "roltypen",
  bronKey: (m) => m.detRol,
  // "Alleen PDF" doesn't point to an OZ roltype, so it is copied as it is
  doelValue: (m) => (m.alleenPdf ? null : m.ozRoltypeUrl),
  withDoelValue: (m, value) => ({ ...m, ozRoltypeUrl: value }),
  translate: byOmschrijving((z) =>
    (z.roltypen ?? []).map(({ url, omschrijving }) => ({ id: url, omschrijving }))
  )
};

const versieUrl = (versieId: string, path: string) => `/api/mappings/versies/${versieId}/${path}`;

async function copyList<T>(
  categorie: ListCategorie<T>,
  bron: CopyVersie,
  doel: CopyVersie
): Promise<CopyMappingsResult> {
  const [bronMappings, doelMappings] = await Promise.all([
    get<T[]>(versieUrl(bron.id, categorie.path)),
    get<T[]>(versieUrl(doel.id, categorie.path))
  ]);

  // start from the mappings of the target, so a mapping that can't be copied keeps its current value there
  const merged = new Map(doelMappings.map((m) => [categorie.bronKey(m), m]));
  const skipped: SkippedMapping[] = [];
  let copied = 0;

  for (const mapping of bronMappings) {
    const value = categorie.doelValue(mapping);
    let result: T | undefined = mapping;

    if (value !== null) {
      const translation = categorie.translate(
        value,
        bron.ozZaaktype,
        doel.ozZaaktype,
        doel.selectielijstJaar
      );
      if ("reden" in translation) {
        skipped.push({
          categorie: categorie.naam,
          bron: categorie.bronKey(mapping),
          reden: translation.reden
        });
        result = undefined;
      } else {
        result = categorie.withDoelValue(mapping, translation.value);
      }
    }

    if (result) {
      merged.set(categorie.bronKey(mapping), result);
      copied++;
    }
  }

  if (copied > 0) {
    await post(versieUrl(doel.id, categorie.path), { mappings: [...merged.values()] });
  }

  return { copied, skipped };
}

type PdfInformatieobjecttypeMapping = { ozInformatieobjecttypeId: string };

async function copyPdfInformatieobjecttype(
  bron: CopyVersie,
  doel: CopyVersie
): Promise<CopyMappingsResult> {
  const path = "informatieobjecttype";
  const mapping = await get<PdfInformatieobjecttypeMapping>(versieUrl(bron.id, path)).catch(
    swallow404
  );
  if (!mapping?.ozInformatieobjecttypeId) {
    return { copied: 0, skipped: [] };
  }

  const translation = byOmschrijving((z) => z.informatieobjecttypen ?? [])(
    mapping.ozInformatieobjecttypeId,
    bron.ozZaaktype,
    doel.ozZaaktype,
    doel.selectielijstJaar
  );
  if ("reden" in translation) {
    return {
      copied: 0,
      skipped: [
        {
          categorie: "PDF informatieobjecttype",
          bron: "Zaakgegevens PDF",
          reden: translation.reden
        }
      ]
    };
  }

  await post(versieUrl(doel.id, path), { ozInformatieobjecttypeId: translation.value });
  return { copied: 1, skipped: [] };
}

/**
 * Copies all mappings of one zaaktype version to another. OZ types are matched on omschrijving,
 * because every version has its own OZ types. Mappings without a match are skipped and returned,
 * and the target keeps its current value for those.
 */
export async function copyMappings(
  bron: CopyVersie,
  doel: CopyVersie
): Promise<CopyMappingsResult> {
  const results = await Promise.all([
    copyList(statussen, bron, doel),
    copyList(resultaattypen, bron, doel),
    copyList(besluittypen, bron, doel),
    copyList(publicatieNiveaus, bron, doel),
    copyList(documenttypen, bron, doel),
    copyList(vertrouwelijkheid, bron, doel),
    copyPdfInformatieobjecttype(bron, doel),
    copyList(roltypen, bron, doel)
  ]);

  return {
    copied: results.reduce((total, r) => total + r.copied, 0),
    skipped: results.flatMap((r) => r.skipped)
  };
}
