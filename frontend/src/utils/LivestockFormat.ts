import moment from "moment";
import type { ChangeDirection } from "@/components/NumberCard.vue";
import type { CardFigure } from "@/types/Livestock";

/** A card's figure for `NumberCard`: `null` becomes NaN, which the card shows as "–". */
export function cardValue(figure: CardFigure): number {
  return figure.value ?? NaN;
}

/** Trend arrow from a figure and its previous-range value; none when either is missing. */
export function cardTrend(figure: CardFigure): { direction?: ChangeDirection; percentChange?: number } {
  const { value, prev } = figure;
  if (value === null || prev === null) return {};
  if (prev === 0) {
    return value === 0 ? { direction: "flat", percentChange: 0 } : {};
  }
  const change = ((value - prev) / Math.abs(prev)) * 100;
  return {
    direction: change > 0 ? "up" : change < 0 ? "down" : "flat",
    percentChange: Math.round(Math.abs(change) * 10) / 10,
  };
}

export function shortDate(iso: string | null): string {
  return iso ? moment(iso).format("DD MMM YY") : "–";
}

/** Bucket key → axis label for the grouping the chart was asked for. */
export function bucketLabel(iso: string, grouping: string): string {
  const date = moment(iso);
  if (grouping === "month") return date.format("MMM YY");
  if (grouping === "quarter") return `Q${date.quarter()} ${date.format("YY")}`;
  return date.format("DD MMM");
}

/** A fresh idempotency key for one write action (the API books a repeated key once). */
export function newActionKey(action: string): string {
  // randomUUID exists only in secure contexts (HTTPS, localhost); a LAN address over HTTP lacks it
  const id =
    typeof crypto.randomUUID === "function"
      ? crypto.randomUUID()
      : `${Date.now().toString(36)}-${Array.from(crypto.getRandomValues(new Uint32Array(3)), (n) => n.toString(36)).join("")}`;
  return `${action}-${id}`;
}

/** "Move to Grow House", or "Move to selling" for the last move. */
export function moveLabel(to: string): string {
  return to === "Selling" ? "Move to selling" : `Move to ${to}`;
}

export function statusColor(status: string): "primary" | "success" | "neutral" | "error" {
  if (status === "Growing") return "primary";
  if (status === "Selling") return "success";
  if (status === "Cancelled") return "error";
  return "neutral";
}
