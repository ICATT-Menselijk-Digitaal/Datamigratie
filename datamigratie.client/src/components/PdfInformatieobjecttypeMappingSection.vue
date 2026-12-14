<template>
  <details class="mapping-section mapping-section--collapsible" :open="initiallyExpanded">
    <summary class="mapping-header-collapsible">
      <span>Informatieobjecttype voor gegenereerde PDF</span>
      <img
        v-if="!isSavedMappingComplete"
        src="@/assets/bi-exclamation-circle-fill.svg"
        alt="Niet compleet"
        class="warning-icon"
      />
    </summary>

    <form @submit.prevent="saveMapping">
      <p :id="omschrijvingId">
        Voor elke zaak wordt er een PDF document gegenereerd waar niet-mapbare zaakgegevens in staan
        die wel gemigreerd moeten worden. Selecteer welk OZ informatieobjecttype deze PDF met
        zaakgegevens krijgt:
      </p>

      <simple-spinner v-if="isLoading" />

      <template v-else>
        <select
          :id="selectId"
          :aria-labelledby="omschrijvingId"
          v-model="selectedInformatieobjecttypeId"
          :disabled="(!isEditing && isMapped) || disabled"
        >
          <option value="">- Kies een informatieobjecttype -</option>
          <option v-for="iot in informatieobjecttypen" :key="iot.id" :value="iot.id">
            {{ iot.omschrijving }}
          </option>
        </select>
        <div v-if="(!isMapped || isEditing) && !disabled" class="form-actions">
          <button type="submit">Informatieobjecttype opslaan</button>
        </div>
        <div v-if="isMapped && !isEditing && !disabled" class="form-actions">
          <button type="button" class="secondary" @click="isEditing = true">
            Informatieobjecttype aanpassen
          </button>
        </div>
      </template>
    </form>
  </details>
</template>

<script setup lang="ts">
import { ref, computed, watch, useId } from "vue";
import SimpleSpinner from "@/components/SimpleSpinner.vue";
import toast from "@/components/toast/toast";
import { get, post, swallow404 } from "@/utils/fetchWrapper";
import type { OZZaaktype } from "@/services/ozService";
import type { PdfInformatieobjecttypeMapping } from "@/types/datamigratie";

interface Props {
  zaaktypeVersieId: string;
  ozZaaktype: OZZaaktype;
  disabled: boolean;
}

const props = defineProps<Props>();

// unique per instance: the section is shown once per zaaktype version
const omschrijvingId = useId();
const selectId = useId();

const emit = defineEmits<{
  (e: "update:complete", value: boolean): void;
}>();

const informatieobjecttypen = computed(() => props.ozZaaktype.informatieobjecttypen ?? []);

const isLoading = ref(false);
const isEditing = ref(false);
const selectedInformatieobjecttypeId = ref("");
const savedInformatieobjecttypeId = ref("");

const isMapped = computed(() => selectedInformatieobjecttypeId.value !== "");
const isSavedMappingComplete = computed(() => savedInformatieobjecttypeId.value !== "");

const initiallyExpanded = ref(true);

const fetchMapping = async () => {
  isLoading.value = true;
  try {
    const response = await get<PdfInformatieobjecttypeMapping>(
      `/api/mappings/versies/${props.zaaktypeVersieId}/informatieobjecttype`
    ).catch(swallow404);

    selectedInformatieobjecttypeId.value = response?.ozInformatieobjecttypeId ?? "";
    savedInformatieobjecttypeId.value = response?.ozInformatieobjecttypeId ?? "";
  } catch (error) {
    toast.add({
      text: `Fout bij ophalen van de PDF informatieobjecttype mapping - ${error}`,
      type: "error"
    });
    throw error;
  } finally {
    isLoading.value = false;
  }
};

const saveMapping = async () => {
  isLoading.value = true;
  try {
    await post(`/api/mappings/versies/${props.zaaktypeVersieId}/informatieobjecttype`, {
      ozInformatieobjecttypeId: selectedInformatieobjecttypeId.value || null
    });

    toast.add({
      text: "Het informatieobjecttype voor de gegenereerde PDF is succesvol opgeslagen."
    });

    await fetchMapping();

    isEditing.value = !isMapped.value;
  } catch (error) {
    toast.add({
      text: `Fout bij opslaan van het informatieobjecttype voor de gegenereerde PDF - ${error}`,
      type: "error"
    });
    throw error;
  } finally {
    isLoading.value = false;
  }
};

watch(
  () => props.zaaktypeVersieId,
  async () => {
    await fetchMapping();
    isEditing.value = !isMapped.value;
    initiallyExpanded.value = !isMapped.value;
  },
  { immediate: true }
);

// only report once the mapping is loaded, so the parent knows when completeness is known
watch([isMapped, isEditing, isLoading], ([mapped, editing, loading]) => {
  if (!loading) emit("update:complete", mapped && !editing);
});
</script>

<style lang="scss" scoped>
summary {
  .warning-icon {
    width: 1em;
    height: 1em;
  }
}

.mapping-section {
  margin-block-end: var(--spacing-small);

  p {
    margin-block: var(--spacing-small);
  }

  select {
    width: 100%;
    margin-block-end: 0;
  }

  .form-actions {
    margin-block-start: var(--spacing-default);
  }
}
</style>
