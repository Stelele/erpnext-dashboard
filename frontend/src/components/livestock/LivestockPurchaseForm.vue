<template>
    <div class="space-y-4">
        <UAlert
            v-if="loadError"
            color="error"
            variant="subtle"
            icon="i-lucide-circle-alert"
            :title="loadError"
        />
        <form v-if="!confirming" class="space-y-4" @submit.prevent="review">
            <p v-if="props.amend" class="text-sm text-muted">
                Amending <strong>{{ props.amend.purchaseInvoice }}</strong>: the original documents
                are cancelled and replaced.
            </p>
            <div class="grid grid-cols-1 md:grid-cols-3 gap-4">
                <UFormField label="Invoice Date" required>
                    <LivestockDateField v-model="invoiceDate" :max="today" :disabled="busy" />
                </UFormField>
                <UFormField label="Supplier" required>
                    <USelectMenu
                        v-model="supplier"
                        :items="suppliers"
                        value-key="name"
                        label-key="supplier_name"
                        placeholder="Select supplier..."
                        class="w-full"
                        :loading="loadingLists"
                        :disabled="busy"
                    >
                        <template #content-bottom>
                            <div class="border-t border-default p-1">
                                <UButton
                                    variant="ghost"
                                    size="xs"
                                    block
                                    @click="createSupplierOpen = true"
                                    >+ Create New Supplier</UButton
                                >
                            </div>
                        </template>
                    </USelectMenu>
                </UFormField>
                <UFormField label="Invoice No.">
                    <UInput
                        v-model="invoiceNumber"
                        placeholder="Optional"
                        class="w-full"
                        :disabled="busy"
                    />
                </UFormField>
            </div>

            <div class="space-y-3">
                <div class="flex items-center justify-between">
                    <span class="text-sm font-medium">Items</span>
                    <UButton
                        variant="outline"
                        icon="i-lucide-plus"
                        size="xs"
                        :disabled="busy"
                        @click="addRow"
                        >Add Item</UButton
                    >
                </div>
                <div
                    v-for="(row, idx) in rows"
                    :key="row.id"
                    class="rounded-md border border-default p-3 space-y-3"
                >
                    <div class="grid grid-cols-2 sm:grid-cols-[minmax(0,1fr)_6rem_7rem] gap-3">
                        <UFormField label="Item" class="col-span-2 sm:col-span-1">
                            <USelectMenu
                                v-model="row.item_code"
                                :items="itemOptions"
                                value-key="value"
                                label-key="label"
                                description-key="description"
                                placeholder="Chicks, feed or medicine..."
                                class="w-full"
                                :loading="loadingLists"
                                :disabled="busy"
                                @update:model-value="onItemPicked(row)"
                            />
                        </UFormField>
                        <UFormField label="Qty">
                            <UInput
                                v-model.number="row.qty"
                                type="number"
                                :min="0"
                                :step="kindOf(row) === 'chicks' ? 1 : 0.01"
                                class="w-full"
                                :disabled="busy"
                            />
                        </UFormField>
                        <UFormField label="Rate">
                            <UInput
                                v-model.number="row.rate"
                                type="number"
                                :min="0"
                                :step="0.01"
                                class="w-full"
                                :disabled="busy"
                            />
                        </UFormField>
                    </div>
                    <div class="flex items-end gap-3">
                        <UFormField
                            v-if="!hasChicks && kindOf(row) === 'input'"
                            label="Charge to batch"
                            class="flex-1 min-w-0"
                        >
                            <USelectMenu
                                v-model="row.batch"
                                :items="batchOptions"
                                value-key="value"
                                label-key="label"
                                description-key="description"
                                placeholder="Pick a batch..."
                                class="w-full"
                                :disabled="busy"
                            />
                        </UFormField>
                        <p v-else class="flex-1 min-w-0 text-sm text-muted">
                            {{ rowNote(row) }}
                        </p>
                        <span class="text-sm font-medium shrink-0 pb-1.5">
                            {{ formatNumber((row.qty || 0) * (row.rate || 0), "decimal") }}
                        </span>
                        <UButton
                            color="error"
                            variant="ghost"
                            icon="i-lucide-trash-2"
                            size="sm"
                            aria-label="Remove item"
                            :disabled="busy || rows.length === 1"
                            @click="removeRow(idx)"
                        />
                    </div>
                </div>
                <p v-if="hasChicks" class="text-sm text-muted">
                    Feed and medicine on this purchase will be charged to the new batch these chicks
                    start.
                </p>
            </div>

            <UAlert
                v-if="problem"
                color="warning"
                variant="subtle"
                icon="i-lucide-triangle-alert"
                :title="problem"
            />
            <div class="flex justify-between items-center pt-4 border-t border-default">
                <span class="text-lg font-bold">Total: {{ formatNumber(total, "currency") }}</span>
                <UButton type="submit" color="primary" :disabled="!!problem || busy">Review</UButton>
            </div>
        </form>

        <div v-else class="space-y-4">
            <p class="text-sm">
                This creates a Purchase Order, Purchase Receipt, Purchase Invoice and a cash Payment
                Entry, each row linked to its batch. Each rate becomes that item's buying price.
                <template v-if="props.amend"> The original documents are cancelled.</template>
                <strong>Stock and the ledgers update immediately.</strong>
            </p>
            <div class="bg-elevated rounded-lg p-4 space-y-2 text-sm">
                <div class="flex justify-between">
                    <span class="text-muted">Supplier</span>
                    <span class="font-medium">{{ supplierName }}</span>
                </div>
                <div v-if="invoiceNumber" class="flex justify-between">
                    <span class="text-muted">Invoice No.</span>
                    <span class="font-medium">{{ invoiceNumber }}</span>
                </div>
                <div class="flex justify-between">
                    <span class="text-muted">Invoice Date</span>
                    <span class="font-medium">{{ shortDate(invoiceDate) }}</span>
                </div>
                <USeparator />
                <div v-for="row in filledRows" :key="row.id" class="flex justify-between gap-2">
                    <span>
                        <span class="font-medium">{{ itemName(row) }}</span>
                        <span class="text-muted"> → {{ destination(row) }}</span>
                    </span>
                    <span class="text-muted shrink-0">
                        {{ row.qty }} × {{ formatNumber(row.rate, "decimal") }} =
                        {{ formatNumber(row.qty * row.rate, "decimal") }}
                    </span>
                </div>
                <USeparator />
                <div class="flex justify-between font-bold">
                    <span>Total</span>
                    <span>{{ formatNumber(total, "currency") }}</span>
                </div>
            </div>
            <UAlert
                v-if="submitError"
                color="error"
                variant="subtle"
                icon="i-lucide-circle-alert"
                :title="submitError"
            />
            <div class="flex justify-end gap-2">
                <UButton color="neutral" variant="outline" :disabled="busy" @click="confirming = false"
                    >Back</UButton
                >
                <UButton color="primary" :loading="busy" @click="submit">
                    {{ props.amend ? "Confirm & Amend" : "Confirm & Submit" }}
                </UButton>
            </div>
        </div>
        <CreateSupplierModal v-model:open="createSupplierOpen" @on-created="onSupplierCreated" />
    </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import moment from "moment";
import type {
    LivestockPurchaseItem,
    LivestockPurchasePayload,
    LivestockPurchaseResult,
    PurchaseBatchOption,
} from "@/types/Livestock";
import CreateSupplierModal from "@/components/CreateSupplierModal.vue";
import LivestockDateField from "@/components/livestock/LivestockDateField.vue";
import { ErpNextService, type SupplierOption } from "@/services/ErpNextService";
import { LivestockService } from "@/services/LivestockService";
import { extractFrappeMessage } from "@/utils/FrappeError";
import { formatNumber } from "@/utils/FormatNumber";
import { newActionKey, shortDate } from "@/utils/LivestockFormat";

export interface LivestockPurchaseAmend {
    purchaseInvoice: string;
    supplier: string;
    invoiceNumber: string;
    invoiceDate: string;
    items: { item_code: string; qty: number; rate: number; batch: string | null }[];
}

interface Row {
    id: number;
    item_code: string | undefined;
    qty: number;
    rate: number;
    batch: string | undefined;
    /** The item whose buying price last filled `rate`: picking it again keeps a typed rate. */
    pricedFor: string | undefined;
}

const props = defineProps<{ amend?: LivestockPurchaseAmend | null }>();
const emit = defineEmits<{
    done: [result: LivestockPurchaseResult];
    "update:busy": [busy: boolean];
}>();

const erpnext = new ErpNextService();
const livestock = new LivestockService();
const today = moment().format("YYYY-MM-DD");

const suppliers = ref<SupplierOption[]>([]);
const items = ref<LivestockPurchaseItem[]>([]);
const batches = ref<PurchaseBatchOption[]>([]);
const loadingLists = ref(false);
const loadError = ref<string | null>(null);

const invoiceDate = ref(today);
const supplier = ref<string | undefined>(undefined);
const invoiceNumber = ref("");
let nextId = 0;
const rows = ref<Row[]>([newRow()]);

const confirming = ref(false);
const busy = ref(false);
const submitError = ref<string | null>(null);
const createSupplierOpen = ref(false);
// One key for this purchase: a retry after a lost response books it once. A failed attempt stores
// nothing, so resubmitting with the same key is safe; a booked one takes a fresh key for the next.
let key = newActionKey(props.amend ? "amend-purchase" : "livestock-purchase");

watch(busy, (v) => emit("update:busy", v));

function newRow(): Row {
    nextId += 1;
    return { id: nextId, item_code: undefined, qty: 1, rate: 0, batch: undefined, pricedFor: undefined };
}

onMounted(async () => {
    if (props.amend) {
        const a = props.amend;
        invoiceDate.value = a.invoiceDate;
        supplier.value = a.supplier;
        invoiceNumber.value = a.invoiceNumber;
        rows.value = a.items.map((i) => ({ ...newRow(), ...i, batch: i.batch ?? undefined, pricedFor: i.item_code }));
    }
    loadingLists.value = true;
    try {
        const [s, i, b] = await Promise.all([
            erpnext.searchSuppliers(""),
            livestock.purchaseItems(),
            livestock.purchaseBatches(),
        ]);
        suppliers.value = s ?? [];
        items.value = i ?? [];
        batches.value = b ?? [];
    } catch (err) {
        loadError.value = extractFrappeMessage(err);
    } finally {
        loadingLists.value = false;
    }
});

const itemOptions = computed(() =>
    items.value.map((i) => ({
        value: i.item_code,
        label: i.item_name,
        description: i.kind === "chicks" ? `Chicks${i.template ? ` · ${i.template}` : ""}` : `Feed / medicine · ${i.stock_uom}`,
    })),
);

const batchOptions = computed(() =>
    batches.value.map((b) => ({ value: b.batch, label: b.batch, description: `Week ${b.week} · ${b.location}` })),
);

function kindOf(row: Row): "chicks" | "input" | undefined {
    return items.value.find((i) => i.item_code === row.item_code)?.kind;
}

/** Start the row at the item's current buying price, as the general purchase form does. */
function onItemPicked(row: Row) {
    if (row.item_code === row.pricedFor) return;
    row.pricedFor = row.item_code;
    const rate = items.value.find((i) => i.item_code === row.item_code)?.buying_rate;
    if (rate != null) row.rate = rate;
}

function rowNote(row: Row): string {
    const kind = kindOf(row);
    if (kind === "chicks") return "Starts a new batch";
    if (kind === "input") return "Charged to the new batch";
    return "";
}

function itemName(row: Row): string {
    return items.value.find((i) => i.item_code === row.item_code)?.item_name ?? row.item_code ?? "";
}

function destination(row: Row): string {
    if (kindOf(row) === "chicks") return "new batch";
    if (hasChicks.value) return "the new batch";
    return row.batch ?? "";
}

const filledRows = computed(() => rows.value.filter((r) => r.item_code));
const hasChicks = computed(() => filledRows.value.some((r) => kindOf(r) === "chicks"));
const total = computed(() => filledRows.value.reduce((sum, r) => sum + (r.qty || 0) * (r.rate || 0), 0));
const supplierName = computed(
    () => suppliers.value.find((s) => s.name === supplier.value)?.supplier_name ?? supplier.value ?? "",
);

/** The first thing stopping this purchase, in the app's own terms; null when it can go. */
const problem = computed<string | null>(() => {
    if (!supplier.value) return "Choose a supplier.";
    if (!invoiceDate.value || invoiceDate.value > today) return "The invoice date can't be in the future.";
    if (!filledRows.value.length) return "Add at least one item.";
    if (filledRows.value.filter((r) => kindOf(r) === "chicks").length > 1)
        return "A livestock purchase can have only one chick row: it starts one batch.";
    for (const r of filledRows.value) {
        if (!(r.qty > 0)) return `${itemName(r)}: the quantity must be more than zero.`;
        if (kindOf(r) === "chicks" && !Number.isInteger(r.qty)) return `${itemName(r)}: chicks come in whole numbers.`;
        if (!(r.rate >= 0)) return `${itemName(r)}: the rate can't be negative.`;
        if (!hasChicks.value && kindOf(r) === "input" && !r.batch)
            return `${itemName(r)} needs a batch (or chicks on this purchase to start one).`;
    }
    return null;
});

function addRow() {
    rows.value.push(newRow());
}

function removeRow(idx: number) {
    if (rows.value.length > 1) rows.value.splice(idx, 1);
}

function review() {
    if (problem.value) return;
    submitError.value = null;
    confirming.value = true;
}

function payload(): LivestockPurchasePayload {
    return {
        supplier: supplier.value ?? "",
        invoice_number: invoiceNumber.value.trim() || undefined,
        invoice_date: invoiceDate.value,
        items: filledRows.value.map((r) => ({
            item_code: r.item_code ?? "",
            qty: r.qty,
            rate: r.rate,
            // the chicks decide the batch; only an input-only purchase names one
            batch: !hasChicks.value && kindOf(r) === "input" ? r.batch : undefined,
        })),
    };
}

async function submit() {
    if (problem.value) return;
    busy.value = true;
    submitError.value = null;
    try {
        const result = props.amend
            ? await livestock.amendPurchase(props.amend.purchaseInvoice, payload(), key)
            : await livestock.createPurchase(payload(), key);
        key = newActionKey(props.amend ? "amend-purchase" : "livestock-purchase");
        emit("done", result);
    } catch (err) {
        submitError.value = extractFrappeMessage(err);
    } finally {
        busy.value = false;
    }
}

function onSupplierCreated(created: SupplierOption) {
    suppliers.value = [...suppliers.value, created];
    supplier.value = created.name;
}
</script>
