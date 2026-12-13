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
        <!-- four cards: two per row on wide screens, so none sits alone -->
        <NumberCard
            v-for="card in statusCards"
            class="lg:col-span-3"
            :key="card.title"
            :title="card.title"
            :value="card.value"
            :direction="card.direction"
            :percent-change="card.percentChange"
            :format="card.format"
            :lower-is-better="card.lowerIsBetter"
        />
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
import DashboardLayout from "@/layouts/DashboardLayout.vue";
import LoadingBar from "@/components/LoadingBar.vue";
import { useFarmOverview } from "@/composables/useFarmOverview";
import { shortDate } from "@/utils/LivestockFormat";

const { data, loading, error, statusCards, aliveChart } = useFarmOverview();
</script>
