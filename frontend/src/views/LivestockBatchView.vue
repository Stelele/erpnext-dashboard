<template>
    <DashboardLayout>
        <div class="col-span-6 flex items-center gap-2">
            <UButton
                variant="ghost"
                color="neutral"
                icon="i-lucide-arrow-left"
                to="/livestock/batches"
                >Batches</UButton
            >
        </div>
        <LoadingBar :loading="loading" class="col-span-6" />
        <UAlert
            v-if="error"
            class="col-span-6"
            color="error"
            variant="subtle"
            icon="i-lucide-circle-alert"
            :title="error"
        />
        <UPageCard v-if="batch" class="col-span-6" :ui="{ container: 'gap-y-2' }">
            <div class="flex flex-wrap items-start justify-between gap-3">
                <div>
                    <div class="flex items-center gap-2">
                        <h2 class="text-xl font-bold">{{ batch.batch }}</h2>
                        <UBadge :color="statusColor(batch.as_of.status)" variant="subtle">{{
                            batch.as_of.status
                        }}</UBadge>
                    </div>
                    <p class="text-sm text-muted mt-1">
                        {{ batch.template }} · placed {{ shortDate(batch.placement_date) }}
                        <template v-if="batch.ended_on"> · ended {{ shortDate(batch.ended_on) }}</template>
                    </p>
                    <p class="text-sm mt-1">
                        Week {{ batch.as_of.week }} ({{ batch.as_of.age_days }} days)
                        <template v-if="stageLabel"> · {{ stageLabel }}</template>
                        <template v-if="batch.as_of.location"> · {{ batch.as_of.location }}</template>
                    </p>
                    <p v-if="data?.period.is_past" class="text-xs text-muted mt-1">
                        Snapshot as of {{ shortDate(data.period.as_of) }}.
                    </p>
                </div>
                <BatchActions
                    :batch="batch"
                    :is-past="data?.period.is_past ?? true"
                    @changed="reload"
                />
            </div>
        </UPageCard>
        <NumberCard
            v-for="card in batch ? cards : []"
            :key="card.title"
            :title="card.title"
            :value="card.value"
            :format="card.format"
        />
        <CardLineChart v-if="data?.daily.length" title="Birds Alive, Daily" :data="aliveChart" />
        <UPageCard
            v-if="data"
            class="col-span-6 min-w-0"
            title="Weeks"
            :ui="{
                container: 'gap-y-1.5',
                wrapper: 'flex-initial items-start',
                title: 'font-bold text-xs uppercase',
            }"
        >
            <UTable
                v-model:expanded="expanded"
                :data="data.weeks"
                :columns="weekColumns"
                :get-row-id="(row: BatchWeek) => String(row.week)"
                :ui="{ tr: 'data-[expanded=true]:bg-elevated/50', root: 'overflow-auto' }"
                @select="onWeekSelect"
            >
                <!-- below lg some columns are hidden; tapping a row shows them all -->
                <template #expanded="{ row }">
                    <dl class="grid grid-cols-2 w-full md:w-1/2 gap-y-1 px-1 md:px-4 text-sm text-wrap">
                        <dt class="text-muted">Dates</dt>
                        <dd>{{ shortDate(row.original.start) }} – {{ shortDate(row.original.end) }}</dd>
                        <dt class="text-muted">Held As</dt>
                        <dd>{{ row.original.stage ?? "–" }}</dd>
                        <dt class="text-muted">Location</dt>
                        <dd>{{ row.original.location ?? "–" }}</dd>
                        <dt class="text-muted">Tasks</dt>
                        <dd>{{ row.original.tasks_done ?? "–" }} / {{ row.original.tasks_total }}</dd>
                        <dt class="text-muted">Photos</dt>
                        <dd>{{ row.original.photos }}</dd>
                        <dt class="text-muted">Week Card</dt>
                        <dd>
                            <a
                                v-if="row.original.job_card && authStore.url"
                                :href="jobCardUrl(row.original.job_card)"
                                target="_blank"
                                rel="noopener"
                                class="text-primary hover:underline"
                                @click.stop
                                >{{ row.original.job_card }}</a
                            >
                            <span v-else class="text-muted">–</span>
                        </dd>
                    </dl>
                </template>
                <template #status-cell="{ row }">
                    <UBadge :color="weekColor(row.original.status)" variant="subtle" size="sm">{{
                        row.original.status
                    }}</UBadge>
                </template>
                <template #job_card-cell="{ row }">
                    <a
                        v-if="row.original.job_card && authStore.url"
                        :href="jobCardUrl(row.original.job_card)"
                        target="_blank"
                        rel="noopener"
                        class="text-primary hover:underline"
                        @click.stop
                        >{{ row.original.job_card }}</a
                    >
                    <span v-else class="text-muted">–</span>
                </template>
            </UTable>
        </UPageCard>
        <UPageCard
            v-if="data?.stays.length"
            class="col-span-6"
            title="Where It Lived"
            :ui="{
                container: 'gap-y-1.5',
                wrapper: 'flex-initial items-start',
                title: 'font-bold text-xs uppercase',
            }"
        >
            <ol class="space-y-2">
                <li
                    v-for="stay in data.stays"
                    :key="`${stay.location}-${stay.from}`"
                    class="flex flex-col sm:flex-row sm:justify-between gap-x-2 text-sm border-l-2 border-primary pl-3"
                >
                    <span>
                        <span class="font-medium">{{ stay.location }}</span>
                        <span class="text-muted"> · held as {{ stay.stage }}</span>
                    </span>
                    <span class="text-muted shrink-0">
                        {{ shortDate(stay.from) }} – {{ stay.to ? shortDate(stay.to) : "now" }}
                    </span>
                </li>
            </ol>
        </UPageCard>
    </DashboardLayout>
</template>

<script setup lang="ts">
import { computed, h, ref, resolveComponent } from "vue";
import { useRoute } from "vue-router";
import type { TableColumn, TableRow } from "@nuxt/ui";
import type { NumberCardProps } from "@/components/NumberCard.vue";
import type { LineChartData } from "@/components/CardLineChart.vue";
import type { BatchDetail, BatchWeek } from "@/types/Livestock";
import DashboardLayout from "@/layouts/DashboardLayout.vue";
import LoadingBar from "@/components/LoadingBar.vue";
import BatchActions from "@/components/livestock/BatchActions.vue";
import { useAuthStore } from "@/stores/AuthStore";
import { useDataStore } from "@/stores/DataStore";
import { useLivestockLoad } from "@/composables/useLivestockLoad";
import { LivestockService } from "@/services/LivestockService";
import { livestockRange } from "@/utils/LivestockPeriod";
import { shortDate, statusColor } from "@/utils/LivestockFormat";
import { formatNumber } from "@/utils/FormatNumber";

const route = useRoute();
const authStore = useAuthStore();
const dataStore = useDataStore();
const livestock = new LivestockService();

const batchCode = computed(() => String(route.params.batch ?? ""));

// the key holds the batch: another batch opened from this page (e.g. a housing link) reuses the component
const { data, loading, error, reload } = useLivestockLoad<BatchDetail>(
    () => `batch_detail:${batchCode.value}:${JSON.stringify(livestockRange(dataStore.currentPeriod))}`,
    () => livestock.batchDetail(batchCode.value, livestockRange(dataStore.currentPeriod)),
);

const batch = computed(() => data.value?.batch ?? null);

// `as_of.stage` is the desk's label: the stage item being grown towards, or "Selling".
const stageLabel = computed(() => {
    const stage = batch.value?.as_of.stage;
    if (!stage || stage === "Selling") return null;
    return `growing ${stage}`;
});

const cards = computed<NumberCardProps[]>(() => {
    const b = batch.value;
    const n = (v: number | undefined) => v ?? NaN;
    return [
        { title: "Birds Alive", value: n(b?.as_of.alive), format: "decimal" },
        { title: "Deaths", value: n(b?.as_of.deaths), format: "decimal" },
        { title: "Birds Sold", value: n(b?.as_of.sold), format: "decimal" },
        { title: "Cost to Date ($)", value: n(b?.as_of.cost_to_date), format: "currency" },
        { title: "Cost per Bird ($)", value: n(b?.as_of.cost_per_bird), format: "currency" },
        { title: "Revenue ($)", value: n(b?.as_of.revenue), format: "currency" },
        {
            title: b?.as_of.status === "Completed" ? "Profit ($)" : "Profit to Date ($)",
            value: n(b?.as_of.profit),
            format: "currency",
        },
        { title: "Deaths in Period", value: n(b?.in_period.deaths), format: "decimal" },
        { title: "Sold in Period", value: n(b?.in_period.sold), format: "decimal" },
        { title: "Feed & Medicine in Period ($)", value: n(b?.in_period.inputs_bought), format: "currency" },
    ];
});

const aliveChart = computed<LineChartData>(() => {
    const days = data.value?.daily ?? [];
    return {
        labels: days.map((d) => shortDate(d.date)),
        datasets: [{ label: "Birds alive", data: days.map((d) => d.alive) }],
    };
});

function weekColor(status: BatchWeek["status"]): "primary" | "neutral" | "success" {
    if (status === "Open") return "primary";
    if (status === "Closed") return "success";
    return "neutral";
}

const UButton = resolveComponent("UButton");
const expanded = ref({});

function jobCardUrl(jobCard: string): string {
    return `${authStore.url}/app/job-card/${encodeURIComponent(jobCard)}`;
}

// Below xl (1280px) the table shows fewer columns and a chevron opens the rest: next to the
// sidebar, all of them don't fit a small laptop either.
function onWeekSelect(_e: Event, row: TableRow<BatchWeek>) {
    if (window.matchMedia("(min-width: 1280px)").matches) return;
    row.toggleExpanded();
}

/** Shown from xl up; below that they're in the expanded row. */
const FROM_XL = { th: "hidden xl:table-cell", td: "hidden xl:table-cell" };

const weekColumns: TableColumn<BatchWeek>[] = [
    {
        id: "expand",
        meta: { class: { th: "table-cell xl:hidden w-0", td: "table-cell xl:hidden w-0" } },
        cell: ({ row }) =>
            h(UButton, {
                color: "neutral",
                variant: "ghost",
                icon: "i-lucide-chevron-down",
                square: true,
                "aria-label": "Expand",
                ui: {
                    leadingIcon: ["transition-transform", row.getIsExpanded() ? "duration-200 rotate-180" : ""],
                },
                onClick: (e: Event) => {
                    e.stopPropagation();
                    row.toggleExpanded();
                },
            }),
    },
    { accessorKey: "week", header: "Week" },
    {
        id: "dates",
        header: "Dates",
        cell: ({ row }) => `${shortDate(row.original.start)} – ${shortDate(row.original.end)}`,
        meta: { class: { th: "hidden md:table-cell", td: "hidden md:table-cell whitespace-nowrap" } },
    },
    { id: "status", header: "Status" },
    {
        accessorKey: "location",
        header: "Location",
        // under it, the stock item the birds were held as that week (the header shows the stage
        // being grown into)
        cell: ({ row }) =>
            row.original.location
                ? h("div", { class: "truncate" }, [
                      h("div", { class: "truncate" }, row.original.location),
                      row.original.stage
                          ? h("div", { class: "text-xs text-muted truncate" }, `held as ${row.original.stage}`)
                          : null,
                  ])
                : "–",
        meta: {
            class: {
                th: "hidden md:table-cell",
                td: "hidden md:table-cell max-w-[180px] lg:max-w-[240px]",
            },
        },
    },
    {
        id: "deaths",
        header: "Deaths",
        cell: ({ row }) => formatNumber(row.original.deaths, "decimal"),
        meta: { class: { td: "text-right tabular-nums", th: "text-right" } },
    },
    {
        id: "tasks",
        header: "Tasks",
        cell: ({ row }) => `${row.original.tasks_done ?? "–"} / ${row.original.tasks_total}`,
        meta: { class: FROM_XL },
    },
    { accessorKey: "photos", header: "Photos", meta: { class: FROM_XL } },
    { id: "job_card", header: "Week Card", meta: { class: FROM_XL } },
];
</script>
