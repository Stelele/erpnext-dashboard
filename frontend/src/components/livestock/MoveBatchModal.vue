<template>
    <UModal
        :open="open"
        :title="title"
        :dismissible="!saving"
        @update:open="onOpenChange"
    >
        <template #body>
            <div v-if="loading" class="space-y-2">
                <USkeleton class="h-6 w-2/3" />
                <USkeleton class="h-24" />
            </div>
            <UAlert
                v-else-if="loadError"
                color="error"
                variant="subtle"
                icon="i-lucide-circle-alert"
                :title="loadError"
            />
            <p v-else-if="!preview" class="text-sm text-muted">
                No move is due for this batch.
            </p>
            <form v-else class="space-y-4" @submit.prevent="submit">
                <div class="bg-elevated rounded-lg p-4 space-y-2 text-sm">
                    <div class="flex justify-between">
                        <span class="text-muted">From</span>
                        <span class="font-medium">{{ preview.from_stage }}</span>
                    </div>
                    <div class="flex justify-between">
                        <span class="text-muted">To</span>
                        <span class="font-medium">{{ preview.to_stage }}</span>
                    </div>
                    <div class="flex justify-between">
                        <span class="text-muted">Due</span>
                        <span class="font-medium">
                            {{ shortDate(preview.due_on) }}
                            <UBadge
                                v-if="preview.overdue"
                                color="error"
                                variant="subtle"
                                size="sm"
                                class="ml-1"
                                >Overdue</UBadge
                            >
                        </span>
                    </div>
                    <div class="flex justify-between">
                        <span class="text-muted">Birds moving</span>
                        <span class="font-medium">{{ formatNumber(preview.alive, "decimal") }}</span>
                    </div>
                    <div class="flex justify-between">
                        <span class="text-muted">Deaths in this stage</span>
                        <span class="font-medium">{{ formatNumber(preview.stage_deaths, "decimal") }}</span>
                    </div>
                    <template v-if="preview.inputs.length">
                        <USeparator />
                        <p class="text-xs font-semibold text-muted uppercase">
                            Feed and medicine used up
                        </p>
                        <div
                            v-for="input in preview.inputs"
                            :key="input.item_code"
                            class="flex justify-between"
                        >
                            <span>{{ input.item_name }}</span>
                            <span class="font-medium">
                                {{ formatNumber(input.qty, "decimal") }} {{ input.uom }}
                            </span>
                        </div>
                    </template>
                </div>
                <UFormField label="Date" required>
                    <UInput
                        v-model="postingDate"
                        type="date"
                        :max="today"
                        class="w-full"
                        :disabled="saving"
                    />
                </UFormField>
                <template v-if="preview.next_role">
                    <UFormField
                        v-if="preview.free_sides.length"
                        :label="`Side of ${preview.next_role}`"
                        required
                    >
                        <USelect
                            v-model="side"
                            :items="preview.free_sides"
                            class="w-full"
                            :disabled="saving"
                        />
                    </UFormField>
                    <UAlert
                        v-else
                        color="warning"
                        variant="subtle"
                        icon="i-lucide-house"
                        title="No free side: empty one first."
                    />
                </template>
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
                        >Confirm move</UButton
                    >
                </div>
            </form>
        </template>
    </UModal>
</template>

<script setup lang="ts">
import { computed, ref, watch } from "vue";
import moment from "moment";
import type { LivestockBatch, MovePreview } from "@/types/Livestock";
import { LivestockService } from "@/services/LivestockService";
import { extractFrappeMessage } from "@/utils/FrappeError";
import { formatNumber } from "@/utils/FormatNumber";
import { newActionKey, shortDate } from "@/utils/LivestockFormat";

const props = defineProps<{ batch: string; to: string }>();
const open = defineModel<boolean>("open", { required: true });
const emit = defineEmits<{ done: [batch: LivestockBatch] }>();

const livestock = new LivestockService();
const today = moment().format("YYYY-MM-DD");

const preview = ref<MovePreview | null>(null);
const loading = ref(false);
const loadError = ref<string | null>(null);
const postingDate = ref(today);
const side = ref<string | undefined>(undefined);
const saving = ref(false);
const error = ref<string | null>(null);
const key = ref(newActionKey("confirm-move"));

// the preview is what will be booked; `to` is the row as last loaded
const title = computed(() => `Move ${props.batch} to ${preview.value?.to_stage ?? props.to}`);

const valid = computed(() => {
    if (!preview.value || !postingDate.value || postingDate.value > today) return false;
    if (preview.value.next_role === null) return true;
    return !!side.value && preview.value.free_sides.includes(side.value);
});

watch(open, async (isOpen) => {
    if (!isOpen) return;
    preview.value = null;
    loadError.value = null;
    error.value = null;
    postingDate.value = today;
    side.value = undefined;
    key.value = newActionKey("confirm-move");
    loading.value = true;
    try {
        preview.value = await livestock.movePreview(props.batch);
        side.value = preview.value?.suggested_side ?? undefined;
    } catch (err) {
        loadError.value = extractFrappeMessage(err);
    } finally {
        loading.value = false;
    }
});

function onOpenChange(value: boolean) {
    if (!value && saving.value) return;
    open.value = value;
}

async function submit() {
    if (!valid.value || !preview.value) return;
    saving.value = true;
    error.value = null;
    try {
        const batch = await livestock.confirmMove({
            batch: props.batch,
            posting_date: postingDate.value,
            key: key.value,
            side: preview.value.next_role === null ? undefined : side.value,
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
