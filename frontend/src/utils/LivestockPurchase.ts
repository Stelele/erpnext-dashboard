import type { PurchaseInvoiceResponse } from "@/types/Expenses";
import type { LivestockPurchaseAmend } from "@/components/livestock/LivestockPurchaseForm.vue";
import { LivestockService } from "@/services/LivestockService";
import { clearLivestockCache } from "@/composables/useLivestockLoad";
import { extractFrappeMessage } from "@/utils/FrappeError";

/** What cancelling a livestock purchase does, for its confirm dialog. */
export const LIVESTOCK_CANCEL_NOTE =
    "This is a livestock purchase: its Purchase Order, Purchase Receipt, Purchase Invoice and " +
    "Payment Entry are cancelled, and a batch its chicks started is cancelled with them (only " +
    "while that batch has no activity).";

/** The livestock purchase form's amend input, from the purchase invoice being amended. */
export function livestockAmendFrom(pi: PurchaseInvoiceResponse["data"]): LivestockPurchaseAmend {
    return {
        purchaseInvoice: pi.name,
        supplier: pi.supplier,
        invoiceNumber: pi.bill_no ?? "",
        invoiceDate: pi.posting_date,
        items: pi.items.map((item) => ({
            item_code: item.item_code,
            qty: item.qty,
            // ERPNext returns currency floats like 0.8500000238; 6 decimals strips that noise (the form takes cents)
            rate: Math.round(item.rate * 1e6) / 1e6,
            batch: item.project ?? null,
        })),
    };
}

/** Cancels a frappe_livestock purchase; returns the server's reason when it refuses, else null. */
export async function cancelLivestockPurchase(purchaseInvoice: string): Promise<string | null> {
    try {
        await new LivestockService().cancelPurchase(purchaseInvoice);
        clearLivestockCache();
        return null;
    } catch (err) {
        // The server cancels the whole chain or nothing (one rolled-back savepoint, checks first),
        // so a refusal leaves the books and this cache unchanged: nothing to clear.
        return extractFrappeMessage(err);
    }
}
