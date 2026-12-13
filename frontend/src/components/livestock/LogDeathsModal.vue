<template>
    <UModal
        :open="open"
        :title="`Log deaths · ${props.batch}`"
        :dismissible="!saving"
        @update:open="onOpenChange"
    >
        <template #body>
            <form class="space-y-4" @submit.prevent="submit">
                <p class="text-sm text-muted">
                    {{ formatNumber(props.alive, "decimal") }} birds alive.
                </p>
                <UFormField label="Birds that died" required>
                    <UInput
                        v-model.number="qty"
                        type="number"
                        :min="1"
                        :max="props.alive"
                        :step="1"
                        class="w-full"
                        :disabled="saving"
                        autofocus
                    />
                </UFormField>
                <UFormField label="Date" required>
                    <UInput
                        v-model="postingDate"
                        type="date"
                        :max="today"
                        class="w-full"
                        :disabled="saving"
                    />
                </UFormField>
                <UFormField label="Reason">
                    <UInput
                        v-model="reason"
                        placeholder="Optional, e.g. weak on arrival"
                        class="w-full"
                        :disabled="saving"
                    />
                </UFormField>
                <UAlert
                    v-if="error"
                    color="error"
                    variant="subtle"
                    icon="i-lucide-circle-alert"
                    :title="error"
                />
                <div class="flex justify-end gap-2">
                    <UButton
                        color="neutral"
                        variant="outline"
                        :disabled="saving"
                        @click="onOpenChange(false)"
                        >Cancel</UButton
                    >
                    <UButton
                        type="submit"
                        color="primary"
                        :loading="saving"
                        :disabled="!valid"
                        >Log deaths</UButton
                    >
                </div>
            </form>
        </template>
    </UModal>
</template>

<script setup lang="ts">
import { computed, ref, watch } from "vue";
import moment from "moment";
import type { LivestockBatch } from "@/types/Livestock";
import { LivestockService } from "@/services/LivestockService";
import { extractFrappeMessage } from "@/utils/FrappeError";
import { formatNumber } from "@/utils/FormatNumber";
import { newActionKey } from "@/utils/LivestockFormat";

const props = defineProps<{ batch: string; alive: number }>();
const open = defineModel<boolean>("open", { required: true });
const emit = defineEmits<{ done: [batch: LivestockBatch] }>();

const livestock = new LivestockService();
const today = moment().format("YYYY-MM-DD");

const qty = ref<number | null>(null);
const postingDate = ref(today);
const reason = ref("");
const saving = ref(false);
const error = ref<string | null>(null);
// One key per opening: a retry of this same entry is booked once.
const key = ref(newActionKey("log-deaths"));

const valid = computed(
    () =>
        Number.isInteger(qty.value) &&
        (qty.value ?? 0) > 0 &&
        (qty.value ?? 0) <= props.alive &&
        !!postingDate.value &&
        postingDate.value <= today,
);

watch(open, (isOpen) => {
    if (!isOpen) return;
    qty.value = null;
    postingDate.value = today;
    reason.value = "";
    error.value = null;
    key.value = newActionKey("log-deaths");
});

function onOpenChange(value: boolean) {
    if (!value && saving.value) return;
    open.value = value;
}

async function submit() {
    if (!valid.value || qty.value === null) return;
    saving.value = true;
    error.value = null;
    try {
        const batch = await livestock.logDeaths({
            batch: props.batch,
            qty: qty.value,
            key: key.value,
            posting_date: postingDate.value,
            reason: reason.value.trim() || undefined,
        });
        open.value = false;
        emit("done", batch);
    } catch (err) {
        error.value = extractFrappeMessage(err);
    } finally {
        saving.value = false;
    }
}
</script>
