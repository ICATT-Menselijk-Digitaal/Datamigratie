import { get } from "@/utils/fetchWrapper";
import type { ZaaktypeOptionItem } from "@/types/datamigratie";

export type OzStatustype = {
  uuid: string;
  omschrijving: string;
  volgnummer: number;
  isEindstatus: boolean;
};

export type OzResultaattype = {
  id: string;
  omschrijving: string;
  url: string;
};

export type OzInformatieobjecttype = {
  id: string;
  omschrijving: string;
  url: string;
};

export type OzBesluittype = {
  id: string;
  omschrijving: string;
  url: string;
};

export type OzRoltype = {
  url: string;
  uuid: string;
  omschrijving: string;
};

export type OZZaaktype = {
  id: string;
  identificatie: string;
  omschrijving: string;
  statustypes?: OzStatustype[];
  resultaattypen?: OzResultaattype[];
  informatieobjecttypen?: OzInformatieobjecttype[];
  besluittypen?: OzBesluittype[];
  roltypen?: OzRoltype[];
  ozZaakVertrouwelijkheidaanduidingen?: ZaaktypeOptionItem[];
  ozDocumentVertrouwelijkheidaanduidingen?: ZaaktypeOptionItem[];
};

/** One OZ zaaktype in the zaaktype dropdown, regardless of how many versions it has */
export type OzZaaktypeOptie = {
  identificatie: string;
  omschrijving: string;
  catalogusId: string;
};

export const ozService = {
  getAllZaaktypes: (): Promise<OzZaaktypeOptie[]> =>
    get<OzZaaktypeOptie[]>(`/api/oz/zaaktypen`).then((ozZaaktypes) =>
      ozZaaktypes.sort((a, b) => a.identificatie.localeCompare(b.identificatie))
    ),
  getZaaktypeById: (ozZaaktypeId: string): Promise<OZZaaktype> =>
    get<OZZaaktype>(`/api/oz/zaaktypen/${ozZaaktypeId}`)
};
