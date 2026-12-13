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
        <!-- the birds as a 2×2, the money as one row of three -->
        <NumberCard
            v-for="card in birdCards"
            class="lg:col-span-3"
            :key="card.title"
            :title="card.title"
            :value="card.value"
            :direction="card.direction"
            :percent-change="card.percentChange"
            :format="card.format"
            :lower-is-better="card.lowerIsBetter"
        />
        <NumberCard
            v-for="card in moneyCards"
            :key="card.title"
            :title="card.title"
            :value="card.value"
            :direction="card.direction"
            :percent-change="card.percentChange"
            :format="card.format"
            :lower-is-better="card.lowerIsBetter"
        />
        <CardBarChart title="Deaths" :data="deathsChart" />
        <CardBarChart title="Birds Sold" :data="soldChart" />
        <CardBarChart title="Feed & Medicine Bought ($)" :data="inputsChart" />
    </DashboardLayout>
</template>

<script setup lang="ts">
import DashboardLayout from "@/layouts/DashboardLayout.vue";
import LoadingBar from "@/components/LoadingBar.vue";
import { useFarmOverview } from "@/composables/useFarmOverview";
import { shortDate } from "@/utils/LivestockFormat";

const { data, loading, error, birdCards, moneyCards, deathsChart, soldChart, inputsChart } = useFarmOverview();
</script>
