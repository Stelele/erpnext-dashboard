# Livestock pages — design

Date: 2026-12-10. Contract: `frappe_livestock/docs/dashboard-handover.md` (the API, its date rules and
its error messages). This document records only the dashboard-side decisions.

## Intent

The `livestock` feature (seeded in #9) is on for farm companies, but it gates nothing yet. The
owner wants the farm visible and operable from the dashboard: how the flock is doing in the
selected period, each batch's life, and the three things done from a phone — buy chicks/feed/
medicine against a batch, log deaths, confirm a stage move. All livestock logic lives in
`frappe_livestock`; the dashboard only displays and forwards.

## Goals / non-goals / anti-goals

- **Goals:** Farm overview page, Batches page with a per-batch page, livestock quick purchase
  (create, amend, cancel), Log deaths, Move to next stage. All driven by the global period filter.
- **Non-goals:** task ticks, diary, photos, templates, houses, settings, sales (stay in the desk);
  weights/feed conversion (no data yet).
- **Anti-goals:** a figure that looks like it belongs to the period but doesn't (`null` shows "–",
  never 0); calling livestock methods for a company without the feature; running
  awesome_dashboard's `amend_full_purchase` on a livestock purchase.

## Decisions

- **Who may write (owner, 2026-12-10):** same rule as every other dashboard write — whoever sees
  the page. Only Admins use the dashboard today, so no Viewer gating is added. The privilege-split
  credential stays the security audit's job.
- **Routes**, all `meta.feature: livestock`: `/livestock` (Farm: where things stand), `/livestock/performance` (Performance: what the period did; split from Farm on owner feedback that one page was too busy), `/livestock/batches` (Batches),
  `/livestock/batches/:batch` (one batch). Three nav items: *Farm*, *Performance* and *Batches*.
- **Service:** `LivestockService` beside `ErpNextService`, sharing one authenticated axios factory.
  Types in `types/Livestock.ts`.
- **Period mapping:** `from/to` = the global period; `prev_*` = `getPreviousPeriod` when one exists;
  grouping day (≤ a week), week (month to semester), month (year, 12 months).
- **Trend arrows** computed from `value`/`prev`; `prev: null` → no arrow. `NumberCard` gains an
  optional "lower is better" flag so more deaths never shows green.
- **Write keys:** a fresh `crypto.randomUUID()` each time a write dialog opens; a retry of the same
  dialog reuses it, so a double-submit or network retry books once.
- **Live-only buttons** (Log deaths, Move) hide when `period.is_past`.
- **Quick purchase:** for a livestock company the Stock page's *Quick Purchase* first asks
  *Livestock* or *General*. The Batches page has its own *Livestock Purchase* button.
- **Amend/cancel routing:** the Expenses list reads the Purchase Invoice's `livestock_purchase`
  at action time and sends livestock rows to the livestock endpoints (the list endpoint is not
  changed).
- **Errors:** `extractFrappeMessage` learns Frappe's `_server_messages`, so a refused write shows
  the app's own sentence (e.g. "Only 487 birds are alive in batch …").

## Left to the builder

Layout, column choice and mobile cards follow the existing pages (Refunds, Stock). The hand-over
§5 component mapping is a suggestion, not a rule.
