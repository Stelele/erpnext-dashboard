<template>
    <UModal
        :open="open"
        title="Bird prices"
        :dismissible="!saving"
        @update:open="onOpenChange"
    >
        <template #body>
            <form class="space-y-4" @submit.prevent="save">
                <p class="text-sm text-muted">
                    The price the till charges for each bird, on the
                    <strong>{{ priceList || "selling" }}</strong> price list. One price covers every
                    batch of that bird.
                </p>
                <UAlert
                    v-if="loadError"
                    color="error"
                    variant="subtle"
                    icon="i-lucide-circle-alert"
                    :title="loadError"
                />
                <div v-if="loading" class="space-y-2">
                    <USkeleton class="h-8 w-full" />
                </div>
                <p v-else-if="!loadError && !rows.length" class="text-sm text-muted">
                    No livestock templates sell birds for this company.
                </p>
                <UFormField
                    v-for="row in rows"
                    :key="row.item_code"
                    :label="row.item_name"
                    :hint="row.saved === null ? 'No price yet' : `Now ${formatNumber(row.saved, 'currency')}`"
                    :description="row.template !== row.item_name ? row.template : undefined"
                >
                    <UInput
                        v-model.number="row.rate"
                        type="number"
                        :min="0.01"
                        :step="0.01"
                        placeholder="Price per bird"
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
                        :disabled="!changed.length || !valid"
                        >Save prices</UButton
                    >
                </div>
            </form>
        </template>
    </UModal>
</template>

<script setup lang="ts">
import { computed, ref, watch } from "vue";
import { useToast } from "@nuxt/ui/composables";
import type { BirdPrice } from "@/types/Livestock";
import { LivestockService } from "@/services/LivestockService";
import { extractFrappeMessage } from "@/utils/FrappeError";
import { formatNumber } from "@/utils/FormatNumber";

interface Row extends BirdPrice {
    /** The price on the list now; `rate` is what the field holds. */
    saved: number | null;
}

const open = defineModel<boolean>("open", { required: true });

const livestock = new LivestockService();
const toast = useToast();

const rows = ref<Row[]>([]);
const priceList = ref("");
const loading = ref(false);
const loadError = ref<string | null>(null);
const saving = ref(false);
const error = ref<string | null>(null);

const changed = computed(() => rows.value.filter((r) => r.rate !== r.saved));
const valid = computed(() => changed.value.every((r) => typeof r.rate === "number" && r.rate > 0));

watch(open, async (isOpen) => {
    if (!isOpen) return;
    error.value = null;
    loadError.value = null;
    loading.value = true;
    try {
        const result = await livestock.birdPrices();
        priceList.value = result.price_list;
        rows.value = result.birds.map((b) => ({ ...b, saved: b.rate }));
    } catch (err) {
        rows.value = [];
        loadError.value = extractFrappeMessage(err);
    } finally {
        loading.value = false;
    }
});

function onOpenChange(value: boolean) {
    if (!value && saving.value) return;
    open.value = value;
}

async function save() {
    if (!changed.value.length || !valid.value) return;
    saving.value = true;
    error.value = null;
    try {
        // one at a time: a refusal names its bird, and the prices saved before it stay saved
        for (const row of changed.value) {
            const result = await livestock.setBirdPrice(row.item_code, row.rate ?? 0);
            row.saved = result.rate;
            row.rate = result.rate;
        }
        open.value = false;
        toast.add({ title: "Bird prices saved", color: "success" });
    } catch (err) {
        error.value = extractFrappeMessage(err);
    } finally {
        saving.value = false;
    }
}
</script>
