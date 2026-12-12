<template>
    <div v-if="canLogDeaths || moveDue" class="flex flex-wrap gap-2" @click.stop>
        <UButton
            v-if="canLogDeaths"
            size="sm"
            variant="outline"
            color="neutral"
            icon="i-lucide-heart-crack"
            @click="deathsOpen = true"
            >Log deaths</UButton
        >
        <UButton
            v-if="moveDue"
            size="sm"
            :color="moveDue.overdue ? 'error' : 'primary'"
            variant="subtle"
            icon="i-lucide-move-right"
            @click="moveOpen = true"
            >{{ moveLabel(moveDue.to) }}</UButton
        >
        <LogDeathsModal
            v-model:open="deathsOpen"
            :batch="props.batch.batch"
            :alive="props.batch.as_of.alive"
            @done="onDone('Deaths logged')"
        />
        <MoveBatchModal
            v-if="moveDue"
            v-model:open="moveOpen"
            :batch="props.batch.batch"
            :to="moveDue.to"
            @done="onDone('Move confirmed')"
        />
    </div>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";
import { useToast } from "@nuxt/ui/composables";
import type { LivestockBatch } from "@/types/Livestock";
import LogDeathsModal from "@/components/livestock/LogDeathsModal.vue";
import MoveBatchModal from "@/components/livestock/MoveBatchModal.vue";
import { moveLabel } from "@/utils/LivestockFormat";

const props = defineProps<{ batch: LivestockBatch; isPast: boolean }>();
const emit = defineEmits<{ changed: [] }>();
const toast = useToast();

const deathsOpen = ref(false);
const moveOpen = ref(false);

const canLogDeaths = computed(
    () =>
        !props.isPast &&
        props.batch.as_of.alive > 0 &&
        ["Growing", "Selling"].includes(props.batch.as_of.status),
);
const moveDue = computed(() => (props.isPast ? null : props.batch.as_of.move_due || null));

function onDone(title: string) {
    toast.add({ title: `${title}: ${props.batch.batch}`, color: "success" });
    emit("changed");
}
</script>
