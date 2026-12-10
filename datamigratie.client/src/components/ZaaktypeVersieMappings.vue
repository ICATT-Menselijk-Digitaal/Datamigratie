<template>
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
</template>

<script setup lang="ts">
import { computed, ref, watch } from "vue";
import type { DETZaaktype } from "@/services/detService";
import type { ZaaktypeVersieModel } from "@/components/ZaaktypeMappingSection.vue";
import StatusMappingSection from "@/components/StatusMappingSection.vue";
import ResultaattypeMappingSection from "@/components/ResultaattypeMappingSection.vue";
import BesluittypeMappingSection from "@/components/BesluittypeMappingSection.vue";
import PublicatieNiveauMappingSection from "@/components/PublicatieNiveauMappingSection.vue";
import DocumenttypeMappingSection from "@/components/DocumenttypeMappingSection.vue";
import VertrouwelijkheidMappingSection from "@/components/VertrouwelijkheidMappingSection.vue";
import PdfInformatieobjecttypeMappingSection from "@/components/PdfInformatieobjecttypeMappingSection.vue";
import RoltypeMappingSection from "@/components/RoltypeMappingSection.vue";

/**
 * The mappings of one OZ zaaktype version (one selectielijst year). Every version has its own mappings.
 */
defineProps<{
  versie: ZaaktypeVersieModel;
  detZaaktype: DETZaaktype;
  disabled: boolean;
}>();

const emit = defineEmits<{
  (e: "update:complete", complete: boolean): void;
}>();

const statusMappingsComplete = ref(false);
const resultaattypeMappingsComplete = ref(false);
const besluittypeMappingsComplete = ref(false);
const publicatieNiveauMappingsComplete = ref(false);
const documenttypeMappingsComplete = ref(false);
const vertrouwelijkheidMappingsComplete = ref(false);
const generatedPdfMappingComplete = ref(false);
const roltypeMappingsComplete = ref(false);

const allIsComplete = computed(
  () =>
    statusMappingsComplete.value &&
    besluittypeMappingsComplete.value &&
    resultaattypeMappingsComplete.value &&
    publicatieNiveauMappingsComplete.value &&
    documenttypeMappingsComplete.value &&
    vertrouwelijkheidMappingsComplete.value &&
    generatedPdfMappingComplete.value &&
    roltypeMappingsComplete.value
);

watch(allIsComplete, (complete) => emit("update:complete", complete), { immediate: true });
</script>
