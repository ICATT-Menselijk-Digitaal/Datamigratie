<template>
  <copy-mappings-control
    v-if="andereVersies.length"
    :doel="versie"
    :bronnen="andereVersies"
    :disabled="disabled"
    @copied="reload"
  />

  <!-- a new key remounts the sections, so they show the copied mappings -->
  <div :key="reloadKey">
    <status-mapping-section
      :zaaktype-versie-id="versie.id"
      :det-zaaktype="detZaaktype"
      :oz-zaaktype="versie.ozZaaktype"
      :disabled="disabled"
      @update:complete="statusMappingsComplete = $event"
    />

    <resultaattype-mapping-section
      :zaaktype-versie-id="versie.id"
      :det-zaaktype="detZaaktype"
      :oz-zaaktype="versie.ozZaaktype"
      :disabled="disabled"
      @update:complete="resultaattypeMappingsComplete = $event"
    />

    <besluittype-mapping-section
      :zaaktype-versie-id="versie.id"
      :det-zaaktype="detZaaktype"
      :oz-zaaktype="versie.ozZaaktype"
      :disabled="disabled"
      @update:complete="besluittypeMappingsComplete = $event"
    />

    <publicatie-niveau-mapping-section
      :zaaktype-versie-id="versie.id"
      :det-zaaktype="detZaaktype"
      :oz-zaaktype="versie.ozZaaktype"
      :disabled="disabled"
      @update:complete="publicatieNiveauMappingsComplete = $event"
    />

    <documenttype-mapping-section
      :zaaktype-versie-id="versie.id"
      :det-zaaktype="detZaaktype"
      :oz-zaaktype="versie.ozZaaktype"
      :disabled="disabled"
      @update:complete="documenttypeMappingsComplete = $event"
    />

    <vertrouwelijkheid-mapping-section
      :zaaktype-versie-id="versie.id"
      :det-zaaktype="detZaaktype"
      :oz-zaaktype="versie.ozZaaktype"
      :disabled="disabled"
      @update:complete="vertrouwelijkheidMappingsComplete = $event"
    />

    <pdf-informatieobjecttype-mapping-section
      :zaaktype-versie-id="versie.id"
      :oz-zaaktype="versie.ozZaaktype"
      :disabled="disabled"
      @update:complete="generatedPdfMappingComplete = $event"
    />

    <roltype-mapping-section
      :zaaktype-versie-id="versie.id"
      :det-zaaktype="detZaaktype"
      :oz-zaaktype="versie.ozZaaktype"
      :disabled="disabled"
      @update:complete="roltypeMappingsComplete = $event"
    />
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from "vue";
import type { DETZaaktype } from "@/services/detService";
import type { ZaaktypeVersieModel } from "@/types/datamigratie";
import StatusMappingSection from "@/components/StatusMappingSection.vue";
import ResultaattypeMappingSection from "@/components/ResultaattypeMappingSection.vue";
import BesluittypeMappingSection from "@/components/BesluittypeMappingSection.vue";
import PublicatieNiveauMappingSection from "@/components/PublicatieNiveauMappingSection.vue";
import DocumenttypeMappingSection from "@/components/DocumenttypeMappingSection.vue";
import VertrouwelijkheidMappingSection from "@/components/VertrouwelijkheidMappingSection.vue";
import PdfInformatieobjecttypeMappingSection from "@/components/PdfInformatieobjecttypeMappingSection.vue";
import RoltypeMappingSection from "@/components/RoltypeMappingSection.vue";
import CopyMappingsControl from "@/components/CopyMappingsControl.vue";

/**
 * The mappings of one OZ zaaktype version (one selectielijst year). Every version has its own mappings.
 */
defineProps<{
  versie: ZaaktypeVersieModel;
  /** The other versions of the zaaktype, to copy mappings from */
  andereVersies: ZaaktypeVersieModel[];
  detZaaktype: DETZaaktype;
  disabled: boolean;
}>();

const reloadKey = ref(0);

const emit = defineEmits<{
  /** undefined while not every section has loaded yet */
  (e: "update:complete", complete: boolean | undefined): void;
}>();

// undefined until the section has loaded and reported whether it is complete
const statusMappingsComplete = ref<boolean>();
const resultaattypeMappingsComplete = ref<boolean>();
const besluittypeMappingsComplete = ref<boolean>();
const publicatieNiveauMappingsComplete = ref<boolean>();
const documenttypeMappingsComplete = ref<boolean>();
const vertrouwelijkheidMappingsComplete = ref<boolean>();
const generatedPdfMappingComplete = ref<boolean>();
const roltypeMappingsComplete = ref<boolean>();

const sectionsComplete = [
  statusMappingsComplete,
  resultaattypeMappingsComplete,
  besluittypeMappingsComplete,
  publicatieNiveauMappingsComplete,
  documenttypeMappingsComplete,
  vertrouwelijkheidMappingsComplete,
  generatedPdfMappingComplete,
  roltypeMappingsComplete
];

const allIsComplete = computed(() =>
  sectionsComplete.some((complete) => complete.value === undefined)
    ? undefined
    : sectionsComplete.every((complete) => complete.value)
);

// the remounted sections report again once they have loaded the copied mappings
function reload() {
  sectionsComplete.forEach((complete) => (complete.value = undefined));
  reloadKey.value++;
}

watch(allIsComplete, (complete) => emit("update:complete", complete), { immediate: true });
</script>
