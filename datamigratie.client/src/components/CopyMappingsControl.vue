<template>
  <form class="copy-mappings" @submit.prevent="copy">
    <label :for="selectId">Mappings kopiëren van</label>
    <div class="copy-mappings-controls">
      <select :id="selectId" v-model="bronId" :disabled="disabled || isCopying" required>
        <option v-for="versie in bronnen" :key="versie.id" :value="versie.id">
          Selectielijst {{ versie.selectielijstJaar }}
        </option>
      </select>
      <button type="submit" class="secondary" :disabled="disabled || isCopying || !bronId">
        Kopiëren
      </button>
      <simple-spinner v-if="isCopying" />
    </div>
  </form>

  <alert-inline v-if="skipped.length" type="warning">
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

  <prompt-modal :dialog="confirmDialog" cancel-text="Annuleren" confirm-text="Ja, kopiëren">
    <h2>Mappings kopiëren</h2>
    <p>
      De mappings van selectielijst {{ gekozenBron?.selectielijstJaar }} worden gekopieerd naar
      selectielijst {{ doel.selectielijstJaar }}. Open Zaak types worden gekoppeld op omschrijving.
    </p>
    <p>
      <strong>Let op:</strong> bestaande mappings van selectielijst
      {{ doel.selectielijstJaar }} worden overschreven waar een match is gevonden.
    </p>
  </prompt-modal>
</template>

<script setup lang="ts">
import { computed, ref, useId, watch } from "vue";
import { useConfirmDialog } from "@vueuse/core";
import AlertInline from "@/components/AlertInline.vue";
import PromptModal from "@/components/PromptModal.vue";
import SimpleSpinner from "@/components/SimpleSpinner.vue";
import toast from "@/components/toast/toast";
import { copyMappings, type CopyVersie, type SkippedMapping } from "@/services/copyMappingsService";

const props = defineProps<{
  doel: CopyVersie;
  /** The other versions of the zaaktype, to copy from */
  bronnen: CopyVersie[];
  disabled: boolean;
}>();

const emit = defineEmits<{
  (e: "copied"): void;
}>();

const selectId = useId();
const bronId = ref("");
const isCopying = ref(false);
const skipped = ref<SkippedMapping[]>([]);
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

  const { isCanceled } = await confirmDialog.reveal();
  if (isCanceled) return;

  isCopying.value = true;
  skipped.value = [];
  try {
    const result = await copyMappings(bron, props.doel);
    skipped.value = result.skipped;
    toast.add({
      text: `${result.copied} mappings gekopieerd van selectielijst ${bron.selectielijstJaar}.`
    });
  } catch (error) {
    toast.add({ text: `Fout bij kopiëren van de mappings - ${error}`, type: "error" });
  } finally {
    isCopying.value = false;
    // also after an error: some categories may have been saved already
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
  margin-block-end: var(--spacing-large);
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
