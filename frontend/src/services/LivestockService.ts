import type { AxiosInstance } from "axios";
import type {
  BatchDetail,
  BatchesInPeriod,
  BirdPrice,
  BirdPrices,
  FarmOverview,
  LivestockBatch,
  LivestockGrouping,
  LivestockPurchaseItem,
  LivestockPurchaseListRow,
  LivestockPurchasePayload,
  LivestockPurchaseResult,
  MovePreview,
  PurchaseBatchOption,
} from "@/types/Livestock";
import { useAuthStore } from "@/stores/AuthStore";
import { createErpNextClient } from "@/services/ErpNextService";

const DASHBOARD = "/api/method/frappe_livestock.api.dashboard";
const PURCHASE = "/api/method/frappe_livestock.api.purchase";

export interface DateRange {
  from: string;
  to: string;
}

/**
 * The frappe_livestock API (contract: frappe_livestock/docs/dashboard-handover.md).
 * Only call it for a company with the `livestock` feature: other sites do not have these methods.
 * Errors are thrown as-is; show them with `extractFrappeMessage`.
 */
export class LivestockService {
  private instance: AxiosInstance;

  public constructor() {
    this.instance = createErpNextClient();
  }

  private get company(): string {
    return useAuthStore().company ?? "";
  }

  private async get<T>(path: string, params: Record<string, unknown>): Promise<T> {
    const resp = await this.instance.get<{ message: T }>(path, { params });
    return resp.data.message;
  }

  private async post<T>(path: string, body: Record<string, unknown>): Promise<T> {
    const resp = await this.instance.post<{ message: T }>(path, body);
    return resp.data.message;
  }

  public farmOverview(range: DateRange, prev: DateRange | null, grouping: LivestockGrouping): Promise<FarmOverview> {
    return this.get(`${DASHBOARD}.farm_overview`, {
      company: this.company,
      from_date: range.from,
      to_date: range.to,
      prev_from_date: prev?.from,
      prev_to_date: prev?.to,
      grouping,
    });
  }

  public batchesInPeriod(range: DateRange): Promise<BatchesInPeriod> {
    return this.get(`${DASHBOARD}.batches_in_period`, {
      company: this.company,
      from_date: range.from,
      to_date: range.to,
    });
  }

  public batchDetail(batch: string, range: DateRange): Promise<BatchDetail> {
    return this.get(`${DASHBOARD}.batch_detail`, { batch, from_date: range.from, to_date: range.to });
  }

  public logDeaths(args: {
    batch: string;
    qty: number;
    key: string;
    posting_date: string;
    reason?: string;
  }): Promise<LivestockBatch> {
    return this.post(`${DASHBOARD}.log_deaths`, { ...args, reason: args.reason || undefined });
  }

  /** What confirming the due move would book, or `null` when no move is due. */
  public movePreview(batch: string): Promise<MovePreview | null> {
    return this.get(`${DASHBOARD}.move_preview`, { batch });
  }

  public confirmMove(args: { batch: string; posting_date: string; key: string; side?: string }): Promise<LivestockBatch> {
    return this.post(`${DASHBOARD}.confirm_move`, { ...args });
  }

  /** The selling price of each bird the company sells, on the price list the till reads. */
  public birdPrices(): Promise<BirdPrices> {
    return this.get(`${DASHBOARD}.bird_prices`, { company: this.company });
  }

  public setBirdPrice(itemCode: string, rate: number): Promise<BirdPrice> {
    return this.post(`${DASHBOARD}.set_bird_price`, { company: this.company, item_code: itemCode, rate });
  }

  public purchaseItems(): Promise<LivestockPurchaseItem[]> {
    return this.get(`${PURCHASE}.livestock_purchase_items`, { company: this.company });
  }

  public purchaseBatches(): Promise<PurchaseBatchOption[]> {
    return this.get(`${PURCHASE}.purchase_batches`, { company: this.company });
  }

  public createPurchase(payload: LivestockPurchasePayload, key: string): Promise<LivestockPurchaseResult> {
    return this.post(`${PURCHASE}.create_livestock_purchase`, { ...payload, company: this.company, key });
  }

  public amendPurchase(
    purchaseInvoice: string,
    payload: LivestockPurchasePayload,
    key: string,
  ): Promise<LivestockPurchaseResult> {
    return this.post(`${PURCHASE}.amend_livestock_purchase`, {
      ...payload,
      purchase_invoice: purchaseInvoice,
      company: this.company,
      key,
    });
  }

  /** The company's submitted livestock purchases (newest first) whose invoice date is in `range`. */
  public async purchasesInPeriod(range: DateRange): Promise<LivestockPurchaseListRow[]> {
    const resp = await this.instance.get<{ data: LivestockPurchaseListRow[] }>("/api/resource/Purchase Invoice", {
      params: {
        filters: JSON.stringify([
          ["company", "=", this.company],
          ["livestock_purchase", "=", 1],
          ["docstatus", "=", 1],
          ["posting_date", "between", [range.from, range.to]],
        ]),
        fields: JSON.stringify(["name", "posting_date", "supplier", "grand_total"]),
        order_by: "posting_date desc, creation desc",
        limit_page_length: 0,
      },
    });
    return resp.data.data;
  }

  public cancelPurchase(purchaseInvoice: string): Promise<{ cancelled: string[] }> {
    return this.post(`${PURCHASE}.cancel_livestock_purchase`, { purchase_invoice: purchaseInvoice });
  }
}
