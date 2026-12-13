<template>
    <DashboardLayout>
        <div class="col-span-6 flex flex-row-reverse gap-2">
            <UButton
                trailing-icon="i-lucide-shopping-cart"
                class="hover:cursor-pointer"
                @click="purchaseOpen = true"
                >Livestock Purchase</UButton
            >
            <UButton
                color="neutral"
                variant="outline"
                trailing-icon="i-lucide-tag"
                class="hover:cursor-pointer"
                @click="pricesOpen = true"
                >Bird prices</UButton
            >
        </div>
        <UPageCard
            class="min-h-96 col-span-6"
            title="Batches"
            :description="periodNote"
            :ui="{
                container: 'gap-y-1.5',
                wrapper: 'flex-initial items-start',
                title: 'font-bold text-xs uppercase',
            }"
        >
            <UAlert
                v-if="error"
                color="error"
                variant="subtle"
                icon="i-lucide-circle-alert"
                :title="error"
            />
            <p v-else-if="data && !data.batches.length" class="py-8 text-center text-sm text-muted">
                No batches were on the farm in this period.
            </p>
            <template v-else>
                <div class="hidden md:block">
                    <UTable
                        :data="data?.batches ?? []"
                        :columns="columns"
                        :loading="loading"
                        :sticky="true"
                        :ui="{ root: 'max-h-[80vh] overflow-auto', tr: 'hover:cursor-pointer', th: 'whitespace-nowrap' }"
                        loading-color="primary"
                        @select="onSelect"
                    >
                        <template #batch-cell="{ row }">
                            <div class="font-medium">{{ row.original.batch }}</div>
                            <div class="text-xs text-muted">
                                placed {{ shortDate(row.original.placement_date) }}
                            </div>
                        </template>
                        <template #status-cell="{ row }">
                            <UBadge
                                :color="statusColor(row.original.as_of.status)"
                                variant="subtle"
                                >{{ row.original.as_of.status }}</UBadge
                            >
                            <div class="text-xs text-muted mt-1">
                                week {{ row.original.as_of.week }}<template v-if="row.original.as_of.location"> · {{ row.original.as_of.location }}</template>
                            </div>
                        </template>
                        <template #actions-cell="{ row }">
                            <BatchActions
                                :batch="row.original"
                                :is-past="data?.period.is_past ?? true"
                                @changed="reload"
                            />
                        </template>
                    </UTable>
                </div>
                <div class="md:hidden space-y-2">
                    <USkeleton v-if="loading && !data" class="h-32" />
                    <UCard
                        v-for="b in data?.batches ?? []"
                        :key="b.batch"
                        class="hover:cursor-pointer"
                        @click="open(b.batch)"
                    >
                        <div class="flex justify-between items-start gap-2">
                            <div>
                                <div class="font-semibold">{{ b.batch }}</div>
                                <div class="text-xs text-muted">
                                    week {{ b.as_of.week }}<template v-if="b.as_of.location"> · {{ b.as_of.location }}</template>
                                </div>
                            </div>
                            <UBadge :color="statusColor(b.as_of.status)" variant="subtle">{{
                                b.as_of.status
                            }}</UBadge>
                        </div>
                        <div class="grid grid-cols-3 gap-2 mt-3 text-sm">
                            <div>
                                <div class="text-xs text-muted">Alive</div>
                                <div class="font-medium">{{ formatNumber(b.as_of.alive, "decimal") }}</div>
                            </div>
                            <div>
                                <div class="text-xs text-muted">Deaths</div>
                                <div class="font-medium">{{ formatNumber(b.as_of.deaths, "decimal") }}</div>
                            </div>
                            <div>
                                <div class="text-xs text-muted">Profit to date</div>
                                <div class="font-medium">{{ formatNumber(b.as_of.profit, "currency") }}</div>
                            </div>
                        </div>
                        <BatchActions
                            class="mt-3"
                            :batch="b"
                            :is-past="data?.period.is_past ?? true"
                            @changed="reload"
                        />
                    </UCard>
                </div>
            </template>
        </UPageCard>
        <!-- Without the Expenses page, this is the only place to amend or cancel a purchase. -->
        <LivestockPurchasesCard
            v-if="!featureStore.hasFeature(FEATURES.expense)"
            ref="purchasesCard"
            @changed="reload"
        />
        <UModal
            :open="purchaseOpen"
            title="Livestock Purchase"
            :dismissible="false"
            :fullscreen="isMobile"
            :ui="{ content: 'sm:max-w-3xl' }"
            @update:open="(v: boolean) => { if (!purchaseBusy) purchaseOpen = v; }"
        >
            <template #body>
                <LivestockPurchaseForm
                    @done="onPurchased"
                    @update:busy="purchaseBusy = $event"
                />
            </template>
        </UModal>
        <BirdPricesModal v-model:open="pricesOpen" />
    </DashboardLayout>
</template>

<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, useTemplateRef } from "vue";
import { useRouter } from "vue-router";
import type { TableColumn, TableRow } from "@nuxt/ui";
import { useToast } from "@nuxt/ui/composables";
import type { BatchesInPeriod, LivestockBatch, LivestockPurchaseResult } from "@/types/Livestock";
import DashboardLayout from "@/layouts/DashboardLayout.vue";
import BatchActions from "@/components/livestock/BatchActions.vue";
import BirdPricesModal from "@/components/livestock/BirdPricesModal.vue";
import LivestockPurchaseForm from "@/components/livestock/LivestockPurchaseForm.vue";
import LivestockPurchasesCard from "@/components/livestock/LivestockPurchasesCard.vue";
import { FEATURES } from "@/constants/features";
import { useFeatureStore } from "@/stores/FeatureStore";
import { useDataStore } from "@/stores/DataStore";
import { useLivestockLoad } from "@/composables/useLivestockLoad";
import { LivestockService } from "@/services/LivestockService";
import { livestockRange } from "@/utils/LivestockPeriod";
import { shortDate, statusColor } from "@/utils/LivestockFormat";
import { formatNumber } from "@/utils/FormatNumber";

const dataStore = useDataStore();
const featureStore = useFeatureStore();
const purchasesCard = useTemplateRef<InstanceType<typeof LivestockPurchasesCard>>("purchasesCard");
const router = useRouter();
const toast = useToast();
const livestock = new LivestockService();

const purchaseOpen = ref(false);
const purchaseBusy = ref(false);
const pricesOpen = ref(false);
const isMobile = ref(false);

const { data, loading, error, reload } = useLivestockLoad<BatchesInPeriod>(
    () => `batches_in_period:${JSON.stringify(livestockRange(dataStore.currentPeriod))}`,
    () => livestock.batchesInPeriod(livestockRange(dataStore.currentPeriod)),
);

const periodNote = computed(() => {
    const p = data.value?.period;
    if (!p) return undefined;
    return `Figures as of ${shortDate(p.as_of)}; "in period" counts ${shortDate(p.from_date)} – ${shortDate(p.to_date)}.`;
});

function syncMobile(mq: MediaQueryList | MediaQueryListEvent) {
    isMobile.value = mq.matches;
}

let mobileQuery: MediaQueryList | null = null;
onMounted(() => {
    mobileQuery = window.matchMedia("(max-width: 767px)");
    syncMobile(mobileQuery);
    mobileQuery.addEventListener("change", syncMobile);
});
onUnmounted(() => mobileQuery?.removeEventListener("change", syncMobile));

function open(batch: string) {
    void router.push(`/livestock/batches/${encodeURIComponent(batch)}`);
}

function onSelect(_e: Event, row: TableRow<LivestockBatch>) {
    open(row.original.batch);
}

function onPurchased(result: LivestockPurchaseResult) {
    purchaseOpen.value = false;
    toast.add({
        title: result.batch
            ? `Purchase submitted: batch ${result.batch} started`
            : `Purchase submitted: ${result.purchase_invoice}`,
        color: "success",
    });
    void reload();
    void purchasesCard.value?.reload();
}

const num = (v: number) => formatNumber(v, "decimal");
const money = (v: number) => formatNumber(v, "currency");

const columns: TableColumn<LivestockBatch>[] = [
    { id: "batch", header: "Batch" },
    { id: "status", header: "Status" },
    { id: "alive", header: "Alive", cell: ({ row }) => num(row.original.as_of.alive), meta: { class: { td: "text-right tabular-nums", th: "text-right" } } },
    { id: "deaths", header: "Deaths", cell: ({ row }) => num(row.original.as_of.deaths), meta: { class: { td: "text-right tabular-nums", th: "text-right" } } },
    { id: "sold", header: "Sold", cell: ({ row }) => num(row.original.as_of.sold), meta: { class: { td: "text-right tabular-nums", th: "text-right" } } },
    { id: "cost_per_bird", header: "Cost / Bird", cell: ({ row }) => money(row.original.as_of.cost_per_bird), meta: { class: { td: "text-right tabular-nums", th: "text-right" } } },
    { id: "profit", header: "Profit to Date", cell: ({ row }) => money(row.original.as_of.profit), meta: { class: { td: "text-right tabular-nums font-medium", th: "text-right" } } },
    {
        id: "in_period",
        header: "In Period",
        cell: ({ row }) => {
            const p = row.original.in_period;
            return `${num(p.deaths)} died · ${num(p.sold)} sold · ${money(p.revenue)}`;
        },
        meta: { class: { td: "text-xs text-muted" } },
    },
    { id: "actions", header: "" },
];
</script>
