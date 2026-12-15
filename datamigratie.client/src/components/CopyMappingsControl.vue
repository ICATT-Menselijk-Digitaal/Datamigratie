<template>
  <form class="copy-mappings" @submit.prevent="copy">
    <label :for="selectId">Mappings kopiëren van</label>
    <div class="copy-mappings-controls">
      <select :id="selectId" v-model="bronId" :disabled="disabled || isBusy" required>
        <option v-for="versie in bronnen" :key="versie.id" :value="versie.id">
          Selectielijst {{ versie.selectielijstJaar }}
        </option>
      </select>
      <button type="submit" class="secondary" :disabled="disabled || isBusy || !bronId">
        Kopiëren
      </button>
      <simple-spinner v-if="isBusy" />
    </div>
  </form>

  <alert-inline v-if="failed.length" type="warning" class="copy-mappings-alert">
    <div class="skipped-mappings">
      <div>
        <p>
          Deze mappings konden niet worden gekopieerd. De mappings van selectielijst
          {{ doel.selectielijstJaar }} zijn hiervoor niet gewijzigd. Probeer het opnieuw.
        </p>
        <ul>
          <li v-for="item in failed" :key="item.categorie">
            {{ item.categorie }}: {{ item.fout }}
          </li>
        </ul>
      </div>
      <button type="button" class="secondary" @click="failed = []">Sluiten</button>
    </div>
  </alert-inline>

  <alert-inline v-if="skipped.length" type="warning" class="copy-mappings-alert">
    <div class="skipped-mappings">
      <div>
        <p>
          Deze mappings zijn niet gekopieerd. Vul ze zelf in voor selectielijst
          {{ doel.selectielijstJaar }}.
        </p>
        <ul>
          <li v-for="(item, index) in skipped" :key="index">
            {{ item.categorie }} "{{ item.bron }}": {{ item.reden }}
          </li>
        </ul>
      </div>
      <button type="button" class="secondary" @click="skipped = []">Sluiten</button>
    </div>
  </alert-inline>

  <prompt-modal
    :dialog="confirmDialog"
    cancel-text="Annuleren"
    :confirm-text="overschreven.length ? 'Ja, overschrijven' : 'Ja, kopiëren'"
  >
    <h2>Mappings kopiëren</h2>
    <p>
      De mappings van selectielijst {{ gekozenBron?.selectielijstJaar }} worden gekopieerd naar
      selectielijst {{ doel.selectielijstJaar }}. Open Zaak types worden gekoppeld op omschrijving.
      Wijzigingen in dit tabblad die nog niet zijn opgeslagen, gaan verloren.
    </p>

    <alert-inline v-if="overschreven.length" type="warning">
      <p>
        <strong>Let op:</strong> selectielijst {{ doel.selectielijstJaar }} heeft al mappings.
        {{
          overschreven.length === 1
            ? "Deze mapping wordt"
            : `Deze ${overschreven.length} mappings worden`
        }}
        overschreven door die van selectielijst {{ gekozenBron?.selectielijstJaar }}:
      </p>
      <ul>
        <li v-for="(item, index) in overschreven" :key="index">
          {{ item.categorie }} "{{ item.bron }}": nu "{{ item.van }}", wordt "{{ item.naar }}"
        </li>
      </ul>
      <p>Weet je zeker dat je deze mappings wilt overschrijven?</p>
    </alert-inline>
  </prompt-modal>
</template>

<script setup lang="ts">
import { computed, ref, useId, watch } from "vue";
import { useConfirmDialog } from "@vueuse/core";
import AlertInline from "@/components/AlertInline.vue";
import PromptModal from "@/components/PromptModal.vue";
import SimpleSpinner from "@/components/SimpleSpinner.vue";
import toast from "@/components/toast/toast";
import {
  copyMappings,
  getOverwrittenMappings,
  type FailedCategorie,
  type OverwrittenMapping,
  type SkippedMapping
} from "@/services/copyMappingsService";
import type { ZaaktypeVersieModel } from "@/types/datamigratie";

const props = defineProps<{
  doel: ZaaktypeVersieModel;
  /** The other versions of the zaaktype, to copy from */
  bronnen: ZaaktypeVersieModel[];
  disabled: boolean;
}>();

const emit = defineEmits<{
  /** true from the confirmed copy until the copy has finished */
  (e: "update:copying", copying: boolean): void;
  (e: "copied"): void;
}>();

const selectId = useId();
const bronId = ref("");
const isCopying = ref(false);
// reading the existing mappings of the target, before the confirmation
const isChecking = ref(false);
const isBusy = computed(() => isCopying.value || isChecking.value);
const overschreven = ref<OverwrittenMapping[]>([]);
const skipped = ref<SkippedMapping[]>([]);
const failed = ref<FailedCategorie[]>([]);
const confirmDialog = useConfirmDialog();

const gekozenBron = computed(() => props.bronnen.find((v) => v.id === bronId.value));

watch(
  () => props.bronnen,
  (bronnen) => {
    if (!bronnen.some((v) => v.id === bronId.value)) bronId.value = bronnen[0]?.id ?? "";
  },
  { immediate: true }
);

async function copy() {
  const bron = gekozenBron.value;
  if (!bron) return;

  // an extra warning in the confirmation when existing mappings of the target would change
  isChecking.value = true;
  try {
    overschreven.value = await getOverwrittenMappings(bron, props.doel);
  } catch {
    toast.add({
      text: "De bestaande mappings konden niet worden gelezen. Probeer het opnieuw.",
      type: "error"
    });
    return;
  } finally {
    isChecking.value = false;
  }

  const { isCanceled } = await confirmDialog.reveal();
  if (isCanceled) return;

  isCopying.value = true;
  emit("update:copying", true);
  skipped.value = [];
  failed.value = [];
  try {
    const result = await copyMappings(bron, props.doel);
    skipped.value = result.skipped;
    failed.value = result.failed;
    toast.add(
      result.failed.length
        ? {
            text: `${result.copied} mappings gekopieerd van selectielijst ${bron.selectielijstJaar}, maar niet alles kon worden gekopieerd.`,
            type: "error"
          }
        : {
            text: `${result.copied} mappings gekopieerd van selectielijst ${bron.selectielijstJaar}.`
          }
    );
  } finally {
    isCopying.value = false;
    emit("update:copying", false);
    // also after a failed category: the other categories have been saved
    emit("copied");
  }
}
</script>

<style scoped lang="scss">
// only as wide as its content, on the right of the tab, with the label above the controls
.copy-mappings {
  display: flex;
  flex-direction: column;
  gap: var(--spacing-small);
  inline-size: fit-content;
  max-inline-size: 100%;
  margin-inline-start: auto;

  label {
    font-weight: var(--font-bold);
  }
}

// the alerts take a full row below the version details and the copy form
.copy-mappings-alert {
  flex-basis: 100%;
}

.copy-mappings-controls {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: var(--spacing-small);

  select,
  button {
    inline-size: auto;
    margin-block-end: 0;
  }

  // the select sizes to its text, so make room for the arrow (a background image)
  select {
    padding-inline-end: calc(var(--spacing-default) * 2 + 1.5rem);
  }
}

// the close button on the right, like the "migratie voltooid" alert
.skipped-mappings {
  display: flex;
  align-items: flex-start;
  gap: var(--spacing-default);

  > div {
    flex: 1;
  }

  p,
  ul {
    margin-block-start: 0;
  }

  ul {
    margin-block-end: 0;
  }

  button {
    flex-shrink: 0;
    margin-block: 0;
  }
}
</style>
