import axios, { type AxiosError, type AxiosInstance } from "axios";

declare module "axios" {
  interface AxiosRequestConfig {
    /**
     * Whether a failed request may be sent again. Defaults to true for GET and
     * false for everything else; set it to true for a read sent as POST.
     * GET requests must never mutate: send writes as POST/PUT/DELETE.
     */
    retry?: boolean;
    /** Internal: how many retries this request has already had. */
    retryCount?: number;
  }
}

const MAX_RETRIES = 3;
const BASE_DELAY_MS = 300;

/**
 * Statuses worth another attempt. ERPNext answers 417 for transient failures,
 * and 5xx usually means a gateway or worker hiccup. 429 is left out on purpose:
 * hammering a rate-limited server with fast retries only makes it worse.
 */
function isTransient(error: AxiosError): boolean {
  if (axios.isCancel(error)) return false;
  const status = error.response?.status;
  if (status === undefined) return true; // network error or timeout
  return status === 417 || status >= 500;
}

function isRetryable(error: AxiosError): boolean {
  const config = error.config;
  if (!config) return false;
  const optIn = config.retry ?? (config.method ?? "get").toLowerCase() === "get";
  return optIn && isTransient(error);
}

/**
 * Retries failed read requests with exponential backoff (300ms, 600ms, 1200ms).
 * Mutations are never retried unless they opt in, so a write that reached the
 * server is not applied twice.
 */
export function retryReads(instance: AxiosInstance): void {
  instance.interceptors.response.use(undefined, async (error: AxiosError) => {
    const config = error.config;
    if (!config || !isRetryable(error)) throw error;

    const attempt = config.retryCount ?? 0;
    if (attempt >= MAX_RETRIES) throw error;
    config.retryCount = attempt + 1;

    await new Promise((resolve) => setTimeout(resolve, BASE_DELAY_MS * 2 ** attempt));
    // Cancelled while waiting: reject as a cancellation, as axios itself would,
    // so callers checking axios.isCancel() don't mistake it for the 417/5xx.
    if (config.signal?.aborted) throw new axios.CanceledError();
    return instance.request(config);
  });
}
