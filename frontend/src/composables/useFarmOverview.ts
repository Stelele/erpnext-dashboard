import { computed } from "vue";
import type { NumberCardProps } from "@/components/NumberCard.vue";
import type { BarChartData } from "@/components/CardBarChart.vue";
import type { LineChartData } from "@/components/CardLineChart.vue";
import type { CardFigure, FarmOverview } from "@/types/Livestock";
import { useDataStore } from "@/stores/DataStore";
import { useLivestockLoad } from "@/composables/useLivestockLoad";
import { LivestockService } from "@/services/LivestockService";
import { livestockGrouping, livestockPrevRange, livestockRange } from "@/utils/LivestockPeriod";
import { bucketLabel, cardTrend, cardValue } from "@/utils/LivestockFormat";

const NO_FIGURE: CardFigure = { value: null, prev: null };

interface CardOptions {
  format?: "decimal" | "currency";
  lowerIsBetter?: boolean;
  trend?: boolean;
}

function card(title: string, figure: CardFigure | undefined, options: CardOptions = {}): NumberCardProps {
  const f = figure ?? NO_FIGURE;
  return {
    title,
    value: cardValue(f),
    format: options.format ?? "decimal",
    lowerIsBetter: options.lowerIsBetter,
    ...(options.trend === false ? {} : cardTrend(f)),
  };
}

/** The farm overview for the selected period, shared by the Farm and Performance pages. */
export function useFarmOverview() {
  const dataStore = useDataStore();
  const livestock = new LivestockService();
  const grouping = computed(() => livestockGrouping(dataStore.currentPeriod));

  const { data, loading, error } = useLivestockLoad<FarmOverview>(
    () =>
      `farm_overview:${JSON.stringify([
        livestockRange(dataStore.currentPeriod),
        livestockPrevRange(dataStore.currentPeriod),
        grouping.value,
      ])}`,
    () =>
      livestock.farmOverview(
        livestockRange(dataStore.currentPeriod),
        livestockPrevRange(dataStore.currentPeriod),
        grouping.value,
      ),
  );

  /** Where the farm stands now (or at the end of a past period). */
  const statusCards = computed<NumberCardProps[]>(() => {
    const c = data.value?.cards;
    const sidesTotal = c?.sides_occupied.total;
    return [
      card("Birds Alive", c?.alive),
      card("Active Batches", c?.active_batches),
      card(sidesTotal ? `Sides Occupied (of ${sidesTotal})` : "Sides Occupied", c?.sides_occupied),
      card("Moves Due", c?.moves_due, { lowerIsBetter: true, trend: false }),
    ];
  });

  /** What happened to the birds during the period. */
  const birdCards = computed<NumberCardProps[]>(() => {
    const c = data.value?.cards;
    return [
      card("Chicks Placed", c?.placed),
      card("Deaths", c?.deaths, { lowerIsBetter: true }),
      card("Mortality (%)", c?.mortality_pct, { lowerIsBetter: true }),
      card("Birds Sold", c?.sold),
    ];
  });

  /** What the period earned and cost. */
  const moneyCards = computed<NumberCardProps[]>(() => {
    const c = data.value?.cards;
    return [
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

  return { data, loading, error, statusCards, birdCards, moneyCards, deathsChart, soldChart, inputsChart, aliveChart };
}
