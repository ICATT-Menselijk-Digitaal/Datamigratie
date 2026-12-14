<template>
  <simple-spinner v-if="isLoading" />
  <form @submit.prevent="submit" v-else-if="detZaaktype">
    <dl>
      <dt>Naam:</dt>
      <dd>{{ detZaaktype.naam }}</dd>

      <dt>Omschrijving:</dt>
      <dd>{{ detZaaktype.omschrijving }}</dd>

      <dt>Functionele identificatie:</dt>
      <dd>{{ detZaaktype.functioneleIdentificatie }}</dd>

      <dt>Actief:</dt>
      <dd>{{ detZaaktype.actief ? "Ja" : "Nee" }}</dd>

      <dt>Aantal gesloten zaken:</dt>
      <dd>{{ detZaaktype?.closedZakenCount }}</dd>

      <dt id="mapping" class="accentuate">Koppeling OZ zaaktype:</dt>
      <dd v-if="!isEditing" class="mapping-display accentuate">
        {{ zaaktypeMapping?.ozZaaktypeIdentificatie }}
      </dd>
      <dd v-else class="mapping-controls accentuate">
        <select name="ozZaaktype" aria-labelledby="mapping" v-model="selectedZaaktypeKey" required>
          <option v-if="!selectedZaaktypeKey" value="">Kies Open Zaak zaaktype</option>
          <option v-for="optie in ozZaaktypes" :value="optieKey(optie)" :key="optieKey(optie)">
            {{ optie.identificatie }} – {{ optie.omschrijving }}
          </option>
        </select>
      </dd>
    </dl>
    <ul class="reset form-buttons" v-if="!disabled && isEditing">
      <li><button type="submit" class="mapping-save-button">Koppeling opslaan</button></li>
      <li>
        <button @click="handleCancel" type="button" class="secondary">Annuleren</button>
      </li>
    </ul>
  </form>
  <button
    type="button"
    class="secondary mapping-edit-button"
    @click="isEditing = true"
    v-if="!disabled && !isEditing"
  >
    Koppeling aanpassen
  </button>
  <zaaktype-change-confirmation-modal
    :dialog="confirmOzZaaktypeChangeDialog"
    warning-text="Als je het Open Zaak zaaktype wijzigt, worden alle bestaande mappings verwijderd."
    description-text="Je moet de mappings opnieuw configureren voor het nieuwe zaaktype."
  />
</template>

<script setup lang="ts">
import { detService, type DETZaaktype } from "@/services/detService";
import { ozService, type OzZaaktypeOptie } from "@/services/ozService";
import type {
  SaveZaaktypeMapping,
  ZaaktypeMapping,
  ZaaktypeMappingModel
} from "@/types/datamigratie";
import { get, post, put, swallow404 } from "@/utils/fetchWrapper";
import { onMounted, ref, watch } from "vue";
import SimpleSpinner from "./SimpleSpinner.vue";
import toast from "./toast/toast";
import ZaaktypeChangeConfirmationModal from "./ZaaktypeChangeConfirmationModal.vue";
import { useConfirmDialog } from "@vueuse/core";

const props = defineProps<{
  detZaaktypeId: string;
  disabled: boolean;
}>();

const model = defineModel<ZaaktypeMappingModel | undefined>("zaaktypeMapping", {
  required: true
});

const emit = defineEmits<{
  (e: "update:detZaaktypeNaam", naam: string): void;
}>();

const isLoading = ref(false);
const isEditing = ref(false);

// An OZ zaaktype is identified by its catalogus and identificatie, not by the id of one of its versions
const optieKey = ({ catalogusId, identificatie }: OzZaaktypeOptie) =>
  `${catalogusId}/${identificatie}`;
const mappingKey = (mapping?: ZaaktypeMapping) =>
  mapping ? `${mapping.ozCatalogusId}/${mapping.ozZaaktypeIdentificatie}` : "";

const selectedZaaktypeKey = ref("");

const zaaktypeMapping = ref<ZaaktypeMapping>();
const ozZaaktypes = ref<OzZaaktypeOptie[]>();
const detZaaktype = ref<DETZaaktype>();
const confirmOzZaaktypeChangeDialog = useConfirmDialog();

const fetchMapping = (id: string) => get<ZaaktypeMapping>(`/api/mapping/${id}`).catch(swallow404);

async function submit() {
  const selected = ozZaaktypes.value?.find(
    (optie) => optieKey(optie) === selectedZaaktypeKey.value
  );
  // no selected value, shouldn't happen because it is required in the form
  if (!selected) {
    return;
  }
  // unchanged, no need to save, exit edit mode
  if (mappingKey(zaaktypeMapping.value) === selectedZaaktypeKey.value) {
    isEditing.value = false;
    return;
  }
  // had a value, but changed, check for confirmation first
  if (zaaktypeMapping.value) {
    const { isCanceled } = await confirmOzZaaktypeChangeDialog.reveal();
    if (isCanceled) {
      isEditing.value = false;
      return;
    }
  }
  isLoading.value = true;
  try {
    const body: SaveZaaktypeMapping = {
      ozZaaktypeIdentificatie: selected.identificatie,
      ozCatalogusId: selected.catalogusId
    };
    if (!zaaktypeMapping.value?.id) {
      await post(`/api/mapping/${props.detZaaktypeId}`, body);
    } else {
      await put(`/api/mapping/${props.detZaaktypeId}`, body);
    }
    zaaktypeMapping.value = await fetchMapping(props.detZaaktypeId);
    isEditing.value = false;
  } catch (error) {
    toast.add({ text: `Fout bij opslaan van de zaaktype mapping - ${error}`, type: "error" });
  } finally {
    isLoading.value = false;
  }
}

watch(
  () => props.detZaaktypeId,
  async (id) => {
    isLoading.value = true;
    try {
      detZaaktype.value = await detService.getZaaktypeById(id);
      emit("update:detZaaktypeNaam", detZaaktype.value.naam);
      zaaktypeMapping.value = await fetchMapping(id);
    } catch (error) {
      toast.add({ text: `Fout bij ophalen van de zaaktype mapping - ${error}`, type: "error" });
    } finally {
      isLoading.value = false;
    }
  },
  { immediate: true }
);

// Counts the loads of the versions, so a slow, older load can't overwrite the result of a newer one
let versiesLoad = 0;

watch(
  [zaaktypeMapping, detZaaktype],
  async ([mapping, detZaaktype]) => {
    if (mapping && detZaaktype) {
      selectedZaaktypeKey.value = mappingKey(mapping);
      const load = ++versiesLoad;
      isLoading.value = true;
      try {
        const versies = await Promise.all(
          mapping.versies.map(async ({ id, selectielijstJaar, ozZaaktypeVersieId }) => ({
            id,
            selectielijstJaar,
            ozZaaktype: await ozService.getZaaktypeById(ozZaaktypeVersieId)
          }))
        );
        if (load !== versiesLoad) return;
        model.value = { id: mapping.id, detZaaktype, versies };
      } catch (error) {
        if (load !== versiesLoad) return;
        // don't keep showing the versions of the previous mapping
        model.value = undefined;
        toast.add({
          text: `Fout bij ophalen van de versies van het Open Zaak zaaktype - ${error}`,
          type: "error"
        });
      } finally {
        if (load === versiesLoad) isLoading.value = false;
      }
    }
  },
  { immediate: true }
);

onMounted(async () => {
  try {
    ozZaaktypes.value = await ozService.getAllZaaktypes();
  } catch (error) {
    toast.add({ text: `Fout bij ophalen van de Open Zaak zaaktypes - ${error}`, type: "error" });
  }
});

function handleCancel() {
  isEditing.value = false;
  selectedZaaktypeKey.value = mappingKey(zaaktypeMapping.value);
}
</script>

<style scoped lang="scss">
@use "@/assets/variables";
dl {
  display: grid;
  margin-block-end: var(--spacing-large);

  dt,
  dd {
    padding-block-end: var(--spacing-default);
  }

  dt {
    padding-inline-start: var(--spacing-small);
    padding-inline-end: var(--spacing-large);
    color: var(--text);
    font-weight: 600;
  }

  dd {
    margin-inline: 0;

    &.mapping-display {
      display: flex;
      gap: var(--spacing-default);
      align-items: center;
      flex-wrap: wrap;
      padding-block: var(--input-padding);
      padding-inline-end: var(--input-padding);
      border: 1px transparent solid;

      .mapping-edit-button {
        white-space: nowrap;
        margin-block-end: 0;
      }
    }

    &.mapping-controls {
      display: flex;
      gap: var(--spacing-default);
      align-items: center;
      flex-wrap: wrap;

      select {
        flex: 1;
        min-width: 200px;
        max-width: 100%;

        option {
          white-space: normal;
          overflow-wrap: break-word;
          word-wrap: break-word;
          padding: var(--spacing-small);
        }
      }

      .mapping-save-button {
        white-space: nowrap;
        margin-block-end: 0;
      }
    }
  }

  select {
    min-inline-size: var(--section-width-small);
    margin-block-end: 0;
  }

  .accentuate {
    background-color: var(--accent-bg);
    padding-block: 0;
    display: flex;
    align-items: center;
  }

  @media (min-width: variables.$breakpoint-md) {
    & {
      grid-template-columns: max-content 1fr;

      dd {
        grid-column: 2;
      }
    }
  }
}

.form-buttons {
  display: flex;
  gap: var(--spacing-small);
}
</style>
