// Shapes served by the frappe_livestock app. Contract: frappe_livestock/docs/dashboard-handover.md.
// `null` always means "not available for this period" and is shown as "–", never as zero.

export type LivestockGrouping = "day" | "week" | "month" | "quarter";

export interface LivestockPeriod {
  from_date: string;
  to_date: string;
  as_of: string;
  is_past: boolean;
}

export interface CardFigure {
  value: number | null;
  prev: number | null;
}

export interface SidesOccupiedFigure extends CardFigure {
  total: number;
}

export interface FarmCards {
  placed: CardFigure;
  deaths: CardFigure;
  mortality_pct: CardFigure;
  sold: CardFigure;
  revenue: CardFigure;
  inputs_bought: CardFigure;
  profit_completed: CardFigure;
  alive: CardFigure;
  active_batches: CardFigure;
  sides_occupied: SidesOccupiedFigure;
  moves_due: CardFigure;
}

export interface FarmCharts {
  deaths: { period: string; value: number }[];
  sold: { period: string; qty: number; revenue: number }[];
  inputs: { period: string; amount: number }[];
  alive: { period: string; value: number }[];
}

export interface HousingSide {
  side: string;
  batch: string | null;
  occupied: boolean;
  resting_days: number | null;
}

export interface HousingHouse {
  house: string;
  role: string;
  sides: HousingSide[];
}

export interface FarmOverview {
  period: LivestockPeriod;
  cards: FarmCards;
  charts: FarmCharts;
  housing: HousingHouse[];
}

export type BatchStatus = "Growing" | "Selling" | "Completed" | "Cancelled";

export interface MoveDue {
  to: string;
  due_on: string;
  overdue: boolean;
}

export interface BatchAsOf {
  status: BatchStatus;
  /** The stage item being grown towards, "Selling", or null (e.g. cancelled). */
  stage: string | null;
  /** null once sold out. */
  location: string | null;
  age_days: number;
  week: number;
  alive: number;
  deaths: number;
  sold: number;
  cost_to_date: number;
  cost_per_bird: number;
  revenue: number;
  profit: number;
  /** A due move, `false` when none is due, `null` for a past period. */
  move_due: MoveDue | false | null;
}

export interface BatchInPeriod {
  deaths: number;
  sold: number;
  revenue: number;
  inputs_bought: number;
}

export interface LivestockBatch {
  batch: string;
  template: string;
  placement_date: string;
  ended_on: string | null;
  as_of: BatchAsOf;
  in_period: BatchInPeriod;
}

export interface BatchesInPeriod {
  period: LivestockPeriod;
  batches: LivestockBatch[];
}

export interface BatchWeek {
  week: number;
  start: string;
  end: string;
  status: "Upcoming" | "Open" | "Closed";
  /** The stock item the birds were held as; null for an upcoming week. */
  stage: string | null;
  location: string | null;
  deaths: number;
  tasks_done: number | null;
  tasks_total: number;
  photos: number;
  job_card: string | null;
}

export interface BatchStay {
  location: string;
  stage: string;
  from: string;
  to: string | null;
}

export interface BatchDay {
  date: string;
  deaths: number;
  sold: number;
  revenue: number;
  inputs_bought: number;
  alive: number;
}

export interface BatchDetail {
  period: LivestockPeriod;
  batch: LivestockBatch;
  weeks: BatchWeek[];
  stays: BatchStay[];
  daily: BatchDay[];
}

export interface MovePreview {
  from_stage: string;
  to_stage: string;
  /** `null` for the move to selling. */
  next_role: string | null;
  due_on: string;
  overdue: boolean;
  alive: number;
  stage_deaths: number;
  inputs: { item_code: string; item_name: string; qty: number; uom: string }[];
  free_sides: string[];
  suggested_side: string | null;
}

export interface LivestockPurchaseItem {
  item_code: string;
  item_name: string;
  kind: "chicks" | "input";
  template: string | null;
  stock_uom: string;
  /** The item's current buying price, or null when it has none. */
  buying_rate: number | null;
}

export interface PurchaseBatchOption {
  batch: string;
  week: number;
  location: string;
  label: string;
}

export interface LivestockPurchaseRow {
  item_code: string;
  qty: number;
  rate: number;
  batch?: string;
}

export interface LivestockPurchasePayload {
  supplier: string;
  items: LivestockPurchaseRow[];
  invoice_number?: string;
  invoice_date: string;
}

/** A submitted livestock purchase as the Batches page lists it. */
export interface LivestockPurchaseListRow {
  name: string;
  posting_date: string;
  supplier: string;
  grand_total: number;
}

export interface LivestockPurchaseResult {
  purchase_order: string;
  purchase_receipt: string;
  purchase_invoice: string;
  payment_entry: string;
  batch: string | null;
}

/** A bird the company sells and its selling price (null when it has none yet). */
export interface BirdPrice {
  template: string;
  item_code: string;
  item_name: string;
  rate: number | null;
}

export interface BirdPrices {
  price_list: string;
  currency: string | null;
  birds: BirdPrice[];
}
