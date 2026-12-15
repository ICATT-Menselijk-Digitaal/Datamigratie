<template>
  <router-link
    :to="{ name: 'detZaaktypes', ...(search && { query: { search } }) }"
    class="button button-secondary"
    >&lt; Terug</router-link
  >

  <h2>e-Suite zaaktype "{{ detZaaktypeNaam || "..." }}"</h2>

  <alert-inline v-if="!isGeneralConfigLoading && !isGeneralConfigComplete" type="warning">
    Let op: de migratie kan pas worden gestart als alle gegevens bij "Algemeen" ook zijn ingevuld.
  </alert-inline>

  <zaaktype-mapping-section
    v-if="detZaaktypeId"
    :det-zaaktype-id="detZaaktypeId"
    :disabled="isThisMigrationRunning"
    v-model:zaaktype-mapping="zaaktypeMapping"
    @update:det-zaaktype-naam="detZaaktypeNaam = $event"
  />

  <template v-if="zaaktypeMapping">
    <h3>Mapping</h3>

    <p>
      Elke zaak wordt gemigreerd met de versie van het Open Zaak zaaktype die hoort bij het
      selectielijstjaar van de zaak. Vul de mappings in voor elk selectielijstjaar.
    </p>

    <auto-selecter v-if="featureFlags.showTestHelpers" />

    <alert-inline v-if="!zaaktypeMapping.versies.length" type="warning">
      Het gekoppelde Open Zaak zaaktype heeft geen gepubliceerde versie met een selectielijstjaar.
      Publiceer in Open Zaak een versie met een selectielijst procestype en koppel het zaaktype
      opnieuw.
    </alert-inline>

    <div role="tablist" aria-label="Selectielijstjaar" class="versie-tabs">
      <button
        v-for="versie in zaaktypeMapping.versies"
        :key="versie.id"
        :id="`versie-tab-${versie.id}`"
        type="button"
        role="tab"
        :aria-selected="versie.selectielijstJaar === actiefJaar"
        :aria-controls="`versie-panel-${versie.id}`"
        @click="kiesJaar(versie.selectielijstJaar)"
      >
        Selectielijst {{ versie.selectielijstJaar }}
        <img
          v-if="versieComplete[versie.id] === false"
          src="@/assets/bi-exclamation-circle-fill.svg"
          alt="Niet compleet"
          class="warning-icon"
        />
      </button>
    </div>

    <!-- every version stays mounted, so the tabs know whether each version is complete -->
    <div
      v-for="versie in zaaktypeMapping.versies"
      v-show="versie.selectielijstJaar === actiefJaar"
      :key="versie.id"
      :id="`versie-panel-${versie.id}`"
      role="tabpanel"
      :aria-labelledby="`versie-tab-${versie.id}`"
    >
      <zaaktype-versie-mappings
        :versie="versie"
        :andere-versies="andereVersies[versie.id] ?? []"
        :det-zaaktype="zaaktypeMapping.detZaaktype"
        :disabled="isThisMigrationRunning"
        @update:complete="versieComplete[versie.id] = $event"
      >
        <template #details>
          <dl class="versie-details">
            <dt>OpenZaak zaaktype versie UUID</dt>
            <dd>{{ versie.ozZaaktype.id }}</dd>

            <dt>Versiedatum</dt>
            <dd>{{ formatDate(versie.ozZaaktype.versiedatum) }}</dd>

            <dt>Selectielijst procestype</dt>
            <dd>{{ procestype(versie) }}</dd>
          </dl>
        </template>
      </zaaktype-versie-mappings>
    </div>

    <menu class="reset" v-if="!error && !isThisMigrationRunning && canStartMigration">
      <li>
        <migreren-button
          :det-zaaktype-id="detZaaktypeId"
          :zaaktype-naam="zaaktypeMapping?.detZaaktype?.naam ?? ''"
        />
      </li>
    </menu>
  </template>

  <migration-history-table v-if="!error" :det-zaaktype-id="detZaaktypeId" />
</template>

<script setup lang="ts">
import { computed, ref, onMounted } from "vue";
import { useRoute } from "vue-router";
import AlertInline from "@/components/AlertInline.vue";
import MigrerenButton from "@/components/MigrerenButton.vue";
import ZaaktypeVersieMappings from "@/components/ZaaktypeVersieMappings.vue";
import MigrationHistoryTable from "@/components/MigrationHistoryTable.vue";
import ZaaktypeMappingSection from "@/components/ZaaktypeMappingSection.vue";
import { useMigration } from "@/composables/migration-store";
import { useGeneralConfig } from "@/composables/use-general-config";
import {
  MigrationStatus,
  type ZaaktypeMappingModel,
  type ZaaktypeVersieModel
} from "@/types/datamigratie";
import { formatDate } from "@/utils/dateFormatter";
import { featureFlags } from "@/config/featureFlags";
import AutoSelecter from "@/components/AutoSelecter.vue";
const { detZaaktypeId } = defineProps<{ detZaaktypeId: string }>();

const route = useRoute();
const search = computed(() => String(route.query.search || "").trim());

const zaaktypeMapping = ref<ZaaktypeMappingModel>();
const detZaaktypeNaam = ref<string>("");

// The selected selectielijst year; the first year until another tab is chosen
const gekozenJaar = ref<number>();
const actiefJaar = computed(() => {
  const versies = zaaktypeMapping.value?.versies ?? [];
  const jaar = gekozenJaar.value;
  return versies.some((v) => v.selectielijstJaar === jaar) ? jaar : versies[0]?.selectielijstJaar;
});

const kiesJaar = (jaar: number) => (gekozenJaar.value = jaar);

// Whether all mappings of a version are complete, per version id; undefined while the version is loading
const versieComplete = ref<Record<string, boolean | undefined>>({});

// The versions each version can copy its mappings from, per version id
const andereVersies = computed<Record<string, ZaaktypeVersieModel[]>>(() => {
  const versies = zaaktypeMapping.value?.versies ?? [];
  return Object.fromEntries(versies.map((v) => [v.id, versies.filter((a) => a.id !== v.id)]));
});

const procestype = ({ ozZaaktype, selectielijstJaar }: ZaaktypeVersieModel) => {
  const procestype = ozZaaktype.selectielijstProcestype;
  return procestype
    ? `${procestype.nummer} ${procestype.naam} (${procestype.jaar})`
    : `Niet beschikbaar (selectielijst ${selectielijstJaar})`;
};

const { error, migration } = useMigration();
const isThisMigrationRunning = computed(
  () =>
    migration.value?.status === MigrationStatus.inProgress &&
    migration.value.detZaaktypeId === detZaaktypeId
);

const {
  isGeneralConfigComplete,
  checkGeneralConfig,
  loading: isGeneralConfigLoading
} = useGeneralConfig();

onMounted(() => {
  checkGeneralConfig();
});

// A migration can only start when every version is fully mapped, like the backend validates
const allIsComplete = computed(() => {
  const versies = zaaktypeMapping.value?.versies ?? [];
  return versies.length > 0 && versies.every((v) => versieComplete.value[v.id] === true);
});

const canStartMigration = computed(
  () => allIsComplete.value && migration.value?.status !== MigrationStatus.inProgress
);
</script>

<style lang="scss" scoped>
@use "@/assets/variables";

.status-mapping {
  margin-block-end: var(--spacing-large);

  h2 {
    font-size: 1.5rem;
    margin-block-end: var(--spacing-small);
  }

  p {
    margin-block-end: var(--spacing-default);
  }
}

// classic folder tabs: the selected tab has the page background and merges with the panel below it,
// the other tabs are muted and sit behind the line
.versie-tabs {
  display: flex;
  flex-wrap: wrap;
  gap: var(--spacing-extrasmall);
  border-block-end: 1px solid var(--border);
  margin-block-end: var(--spacing-default);

  button {
    display: flex;
    align-items: center;
    gap: var(--spacing-small);
    margin: 0 0 -1px;
    border: 1px solid var(--border);
    border-radius: var(--standard-border-radius) var(--standard-border-radius) 0 0;
    background-color: var(--accent-bg);
    color: var(--text-light);
    font-weight: normal;

    // overrides the accent hover of the base button styles
    &:hover {
      background-color: var(--bg);
      border-color: var(--border);
      color: var(--text);
    }

    &[aria-selected="true"] {
      background-color: var(--bg);
      border-block-end-color: var(--bg);
      color: var(--text);
      font-weight: 600;
    }
  }

  .warning-icon {
    width: 1em;
    height: 1em;
  }
}

.versie-details {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: var(--spacing-small) var(--spacing-default);
  margin: 0;

  // bold like the mapping table headers; the global dt style is light
  dt {
    color: var(--text);
    font-weight: var(--font-bold);
  }

  dd {
    margin: 0;
  }
}

menu {
  display: flex;
  flex-direction: column;
  gap: var(--spacing-default);

  li > * {
    text-align: center;
    inline-size: 100%;
  }

  @media (min-width: variables.$breakpoint-md) {
    & {
      flex-direction: row;
    }
  }

  &.edit-menu {
    @media (min-width: variables.$breakpoint-md) {
      li:only-of-type {
        margin-inline-start: auto;
        margin-inline-end: 0;
      }
    }
  }
}
</style>
