import axios from "axios";

export interface FrappeErrorData {
    exception?: unknown;
    message?: unknown;
    _server_messages?: unknown;
}

/** The first message `frappe.throw` queued, as plain text. */
function firstServerMessage(raw: unknown): string | undefined {
    if (typeof raw !== "string") return undefined;
    try {
        const messages: unknown = JSON.parse(raw);
        if (!Array.isArray(messages) || typeof messages[0] !== "string") return undefined;
        const first: unknown = JSON.parse(messages[0]);
        const text =
            typeof first === "object" && first !== null && "message" in first
                ? (first as { message: unknown }).message
                : first;
        if (typeof text !== "string") return undefined;
        const doc = new DOMParser().parseFromString(text, "text/html");
        return doc.body.textContent?.trim() || undefined;
    } catch {
        return undefined;
    }
}

export function extractFrappeMessage(err: unknown): string {
    if (axios.isAxiosError(err)) {
        const data = err.response?.data as FrappeErrorData | undefined;
        if (data?.message && typeof data.message === "string") {
            return data.message;
        }
        // frappe.throw puts the sentence meant for people here.
        const serverMessage = firstServerMessage(data?._server_messages);
        if (serverMessage) return serverMessage;
        // Frappe often sets message to a generic "Internal Server Error"
        // while exception holds the real reason; this must beat the generic
        // axios message ("Request failed with status code N"), which is
        // always non-empty. Full text goes to the console for the owner;
        // the UI shows a bounded slice so raw tracebacks never render verbatim.
        if (typeof data?.exception === "string" && data.exception) {
            console.warn("[frappe]", data.exception);
            return data.exception.slice(0, 160);
        }
        if (err.message) return err.message;
    }
    if (err instanceof Error && err.message) return err.message;
    return "Something went wrong. Please try again.";
}
