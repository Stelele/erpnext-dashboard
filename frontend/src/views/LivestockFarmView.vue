<template>
    <DashboardLayout>
        <LoadingBar :loading="loading" class="col-span-6" />
        <UAlert
            v-if="error"
            class="col-span-6"
            color="error"
            variant="subtle"
            icon="i-lucide-circle-alert"
            :title="error"
        />
        <p v-if="data?.period.is_past" class="col-span-6 text-sm text-muted">
            Snapshot as of {{ shortDate(data.period.as_of) }}.
        </p>
        <NumberCard
            v-for="card in cards"
            :key="card.title"
            :title="card.title"
            :value="card.value"
            :direction="card.direction"
            :percent-change="card.percentChange"
            :format="card.format"
            :lower-is-better="card.lowerIsBetter"
        />
        <!-- the charts start on their own row whatever the card count -->
        <div class="col-span-6 lg:col-span-full h-0" aria-hidden="true" />
        <CardBarChart title="Deaths" :data="deathsChart" />
        <CardBarChart title="Birds Sold" :data="soldChart" />
        <CardBarChart title="Feed & Medicine Bought ($)" :data="inputsChart" />
        <CardLineChart title="Birds Alive" :data="aliveChart" />
        <UPageCard
            class="col-span-6"
            title="Housing"
            :ui="{
                container: 'gap-y-1.5',
                wrapper: 'flex-initial items-start',
                title: 'font-bold text-xs uppercase',
            }"
        >
            <p v-if="data && !data.housing.length" class="text-sm text-muted">
                No houses are set up yet.
            </p>
            <div class="grid gap-4 md:grid-cols-2">
                <div v-for="house in data?.housing ?? []" :key="house.house">
                    <p class="font-semibold">{{ house.house }}</p>
                    <p class="text-xs text-muted mb-2">{{ house.role }}</p>
                    <div class="space-y-2">
                        <div
                            v-for="side in house.sides"
                            :key="side.side"
                            class="flex items-center justify-between gap-2 rounded-md border border-default px-3 py-2 text-sm"
                        >
                            <span class="truncate">{{ side.side }}</span>
                            <span class="shrink-0 flex items-center gap-2">
                                <template v-if="side.occupied">
                                    <RouterLink
                                        v-if="side.batch"
                                        :to="`/livestock/batches/${encodeURIComponent(side.batch)}`"
                                        class="text-primary font-medium hover:underline"
                                        >{{ side.batch }}</RouterLink
                                    >
                                    <UBadge color="primary" variant="subtle" size="sm">Occupied</UBadge>
                                </template>
                                <template v-else>
                                    <span v-if="side.resting_days !== null" class="text-muted">
                                        resting {{ side.resting_days }}
                                        {{ side.resting_days === 1 ? "day" : "days" }}
                                    </span>
                                    <UBadge color="neutral" variant="subtle" size="sm">Empty</UBadge>
                                </template>
                            </span>
                        </div>
                    </div>
                </div>
            </div>
        </UPageCard>
    </DashboardLayout>
</template>

<script setup lang="ts">
import { computed } from "vue";
import type { NumberCardProps } from "@/components/NumberCard.vue";
import type { BarChartData } from "@/components/CardBarChart.vue";
import type { LineChartData } from "@/components/CardLineChart.vue";
import type { CardFigure, FarmOverview } from "@/types/Livestock";
import DashboardLayout from "@/layouts/DashboardLayout.vue";
import LoadingBar from "@/components/LoadingBar.vue";
import { useDataStore } from "@/stores/DataStore";
import { useLivestockLoad } from "@/composables/useLivestockLoad";
import { LivestockService } from "@/services/LivestockService";
import { livestockGrouping, livestockPrevRange, livestockRange } from "@/utils/LivestockPeriod";
import { bucketLabel, cardTrend, cardValue, shortDate } from "@/utils/LivestockFormat";

const dataStore = useDataStore();
const livestock = new LivestockService();

const grouping = computed(() => livestockGrouping(dataStore.currentPeriod));

const { data, loading, error } = useLivestockLoad<FarmOverview>(() =>
    livestock.farmOverview(
        livestockRange(dataStore.currentPeriod),
        livestockPrevRange(dataStore.currentPeriod),
        grouping.value,
    ),
);

const NO_FIGURE: CardFigure = { value: null, prev: null };

function card(
    title: string,
    figure: CardFigure | undefined,
    options: { format?: "decimal" | "currency"; lowerIsBetter?: boolean; trend?: boolean } = {},
): NumberCardProps {
    const f = figure ?? NO_FIGURE;
    return {
        title,
        value: cardValue(f),
        format: options.format ?? "decimal",
        lowerIsBetter: options.lowerIsBetter,
        ...(options.trend === false ? {} : cardTrend(f)),
    };
}

const cards = computed<NumberCardProps[]>(() => {
    const c = data.value?.cards;
    const sidesTotal = c?.sides_occupied.total;
    return [
        card("Birds Alive", c?.alive),
        card("Active Batches", c?.active_batches),
        card(sidesTotal ? `Sides Occupied (of ${sidesTotal})` : "Sides Occupied", c?.sides_occupied),
        card("Moves Due", c?.moves_due, { lowerIsBetter: true, trend: false }),
        card("Chicks Placed", c?.placed),
        card("Deaths", c?.deaths, { lowerIsBetter: true }),
        card("Mortality (%)", c?.mortality_pct, { lowerIsBetter: true }),
        card("Birds Sold", c?.sold),
        card("Revenue ($)", c?.revenue, { format: "currency" }),
        card("Feed & Medicine ($)", c?.inputs_bought, { format: "currency" }),
        card("Profit, Completed Batches ($)", c?.profit_completed, { format: "currency", trend: false }),
    ];
});

function labels(rows: { period: string }[]): string[] {
    return rows.map((r) => bucketLabel(r.period, grouping.value));
}

const deathsChart = computed<BarChartData>(() => {
    const rows = data.value?.charts.deaths ?? [];
    return { labels: labels(rows), datasets: [{ label: "Deaths", data: rows.map((r) => r.value) }] };
});

const soldChart = computed<BarChartData>(() => {
    const rows = data.value?.charts.sold ?? [];
    return { labels: labels(rows), datasets: [{ label: "Birds sold", data: rows.map((r) => r.qty) }] };
});

const inputsChart = computed<BarChartData>(() => {
    const rows = data.value?.charts.inputs ?? [];
    return { labels: labels(rows), datasets: [{ label: "Bought ($)", data: rows.map((r) => r.amount) }] };
});

const aliveChart = computed<LineChartData>(() => {
    const rows = data.value?.charts.alive ?? [];
    return rows.length
        ? { labels: labels(rows), datasets: [{ label: "Birds alive", data: rows.map((r) => r.value) }] }
        : { labels: [], datasets: [] };
});
</script>
