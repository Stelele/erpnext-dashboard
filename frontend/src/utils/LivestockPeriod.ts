import type { DateRange } from "@/services/LivestockService";
import type { LivestockGrouping } from "@/types/Livestock";
import { getPeriodDateRange, getPreviousPeriod, type Period } from "@/utils/PeriodUtilities";

/** The global period as the livestock API's `from_date`/`to_date`. */
export function livestockRange(period: Period): DateRange {
  const { start, end } = getPeriodDateRange(period);
  return { from: start, to: end };
}

/** The range before the selected one, for trend arrows; `null` when the period has none. */
export function livestockPrevRange(period: Period): DateRange | null {
  const prev = getPreviousPeriod(period) as Period | undefined;
  return prev ? livestockRange(prev) : null;
}

/** Chart buckets small enough to show a shape, few enough to read. */
export function livestockGrouping(period: Period): LivestockGrouping {
  switch (period) {
    case "Today":
    case "Yesterday":
    case "This Week":
    case "Last Week":
      return "day";
    case "This Year":
    case "Last Year":
    case "Last 12 Months":
      return "month";
    default:
      return "week";
  }
}
