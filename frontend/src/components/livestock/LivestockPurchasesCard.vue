<template>
    <UPageCard
        class="col-span-6"
        title="Livestock Purchases"
        description="Purchases invoiced in this period. Amending or cancelling one changes its whole chain."
        :ui="{
            container: 'gap-y-1.5',
            wrapper: 'flex-initial items-start',
            title: 'font-bold text-xs uppercase',
        }"
    >
        <UAlert v-if="error" color="error" variant="subtle" icon="i-lucide-circle-alert" :title="error" />
        <p v-else-if="data && !data.length" class="py-6 text-center text-sm text-muted">
            No livestock purchases were invoiced in this period.
        </p>
        <UTable
            v-else
            :data="data ?? []"
            :columns="columns"
            :loading="loading"
            :ui="{ root: 'max-h-[60vh] overflow-auto', th: 'whitespace-nowrap' }"
            loading-color="primary"
        >
            <template #actions-cell="{ row }">
                <div class="flex justify-end gap-2">
                    <UButton
                        size="sm"
                        variant="outline"
                        :loading="opening === row.original.name"
                        :disabled="opening !== null"
                        @click="onAmend(row.original.name)"
                        >Amend</UButton
                    >
                    <UButton
                        size="sm"
                        color="error"
                        variant="outline"
                        :disabled="opening !== null"
                        @click="pendingCancel = row.original.name"
                        >Cancel</UButton
                    >
                </div>
            </template>
        </UTable>
    </UPageCard>
    <UModal
        :open="pendingCancel !== null"
        title="Cancel Purchase"
        :dismissible="false"
        @update:open="(v: boolean) => { if (!v && !cancelling) pendingCancel = null; }"
    >
        <template #body>
            <div class="p-4 space-y-4">
                <p class="text-sm">Cancel Purchase <strong>{{ pendingCancel }}</strong>?</p>
                <p class="text-sm text-[var(--ui-text)]">
                    {{ LIVESTOCK_CANCEL_NOTE }}
                    <strong>This action cannot be reversed.</strong>
                </p>
                <div class="flex justify-end gap-2">
                    <UButton color="neutral" variant="outline" :disabled="cancelling" @click="pendingCancel = null"
                        >Keep It</UButton
                    >
                    <UButton color="error" :loading="cancelling" @click="confirmCancel">Cancel Purchase</UButton>
                </div>
            </div>
        </template>
    </UModal>
    <UModal
        :open="amendData !== null"
        title="Amend Livestock Purchase"
        :dismissible="false"
        :ui="{ content: 'sm:max-w-3xl' }"
        @update:open="(v: boolean) => { if (!v && !amendBusy) amendData = null; }"
    >
        <template #body>
            <LivestockPurchaseForm
                v-if="amendData"
                :amend="amendData"
                @done="onAmended"
                @update:busy="amendBusy = $event"
            />
        </template>
    </UModal>
</template>

<script setup lang="ts">
import { ref } from "vue";
import type { TableColumn } from "@nuxt/ui";
import { useToast } from "@nuxt/ui/composables";
import type { LivestockPurchaseListRow, LivestockPurchaseResult } from "@/types/Livestock";
import LivestockPurchaseForm, { type LivestockPurchaseAmend } from "@/components/livestock/LivestockPurchaseForm.vue";
import { useDataStore } from "@/stores/DataStore";
import { useLivestockLoad } from "@/composables/useLivestockLoad";
import { ErpNextService } from "@/services/ErpNextService";
import { LivestockService } from "@/services/LivestockService";
import { livestockRange } from "@/utils/LivestockPeriod";
import { shortDate } from "@/utils/LivestockFormat";
import { formatNumber } from "@/utils/FormatNumber";
import { LIVESTOCK_CANCEL_NOTE, cancelLivestockPurchase, livestockAmendFrom } from "@/utils/LivestockPurchase";

/**
 * Amend and cancel for livestock purchases, for a company without the Expenses page
 * (which offers both for every purchase).
 */
const emit = defineEmits<{ changed: [] }>();

const dataStore = useDataStore();
const toast = useToast();
const erpnext = new ErpNextService();
const livestock = new LivestockService();

const { data, loading, error, reload } = useLivestockLoad<LivestockPurchaseListRow[]>(
    () => `purchases_in_period:${JSON.stringify(livestockRange(dataStore.currentPeriod))}`,
    () => livestock.purchasesInPeriod(livestockRange(dataStore.currentPeriod)),
);

/** The purchase whose invoice is being fetched for its amend form; blocks the other buttons. */
const opening = ref<string | null>(null);
const pendingCancel = ref<string | null>(null);
const cancelling = ref(false);
const amendData = ref<LivestockPurchaseAmend | null>(null);
const amendBusy = ref(false);

async function onAmend(name: string) {
    opening.value = name;
    const pi = await erpnext.getPurchaseInvoice(name);
    opening.value = null;
    if (!pi?.data) {
        toast.add({ title: `Could not load purchase ${name}`, color: "error" });
        return;
    }
    amendData.value = livestockAmendFrom(pi.data);
}

async function afterChange() {
    // the cancel or amend cleared the livestock cache; refetch this list and the batches
    await reload();
    emit("changed");
    void dataStore.update();
}

async function confirmCancel() {
    const name = pendingCancel.value;
    if (!name) return;
    cancelling.value = true;
    const refusal = await cancelLivestockPurchase(name);
    cancelling.value = false;
    pendingCancel.value = null;
    if (refusal !== null) {
        toast.add({ title: refusal || `Failed to cancel purchase ${name}`, color: "error" });
        return;
    }
    toast.add({ title: `Purchase ${name} cancelled`, color: "success" });
    await afterChange();
}

async function onAmended(result: LivestockPurchaseResult) {
    amendData.value = null;
    toast.add({ title: `Purchase amended: PI ${result.purchase_invoice}`, color: "success" });
    await afterChange();
}

// the page reloads the list after a purchase made from its own button
defineExpose({ reload });

const columns: TableColumn<LivestockPurchaseListRow>[] = [
    { accessorKey: "name", header: "Invoice" },
    { id: "date", header: "Date", cell: ({ row }) => shortDate(row.original.posting_date) },
    { accessorKey: "supplier", header: "Supplier" },
    {
        id: "amount",
        header: "Amount",
        cell: ({ row }) => formatNumber(row.original.grand_total, "currency"),
        meta: { class: { td: "text-right tabular-nums", th: "text-right" } },
    },
    { id: "actions", header: "" },
];
</script>
