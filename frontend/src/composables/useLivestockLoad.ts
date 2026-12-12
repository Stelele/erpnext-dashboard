import { onMounted, ref, watch, type Ref } from "vue";
import { useRouter } from "vue-router";
import { useAuthStore } from "@/stores/AuthStore";
import { useDataStore } from "@/stores/DataStore";
import { useFeatureStore } from "@/stores/FeatureStore";
import { FEATURES } from "@/constants/features";
import { useLatestCall } from "@/composables/useLatestCall";
import { extractFrappeMessage } from "@/utils/FrappeError";

/**
 * Responses kept until the dashboard's 5-minute refresh, as the other pages keep theirs in the
 * data store: opening a page already seen in this cycle costs no request.
 */
const cache = new Map<string, unknown>();

/** Forget every livestock response, e.g. after a purchase changed the farm. */
export function clearLivestockCache(): void {
  cache.clear();
}

/**
 * Loads one livestock page's data for `key` (the request's arguments), from the cache when this
 * refresh cycle already fetched it, keeping only the newest response. Leaves for the Overview when
 * the company has no livestock feature, so the livestock methods are never called on a site
 * without them. `reload` is for after a change: it drops every cached response and fetches anew.
 */
export function useLivestockLoad<T>(
  key: () => string,
  fetch: () => Promise<T>,
): {
  data: Ref<T | null>;
  loading: Ref<boolean>;
  error: Ref<string | null>;
  reload: () => Promise<void>;
} {
  const authStore = useAuthStore();
  const dataStore = useDataStore();
  const featureStore = useFeatureStore();
  const router = useRouter();
  const guard = useLatestCall();

  const data = ref<T | null>(null) as Ref<T | null>;
  const loading = ref(false);
  const error = ref<string | null>(null);

  const fullKey = () => `${authStore.url}|${authStore.company}|${key()}`;

  async function load(): Promise<void> {
    if (!authStore.url) return;
    if (!featureStore.hasFeature(FEATURES.livestock)) {
      await router.replace("/");
      return;
    }
    const k = fullKey();
    if (cache.has(k)) {
      guard.start(); // a slower fetch for an older key must not overwrite this
      data.value = cache.get(k) as T;
      loading.value = false;
      error.value = null;
      return;
    }
    const seq = guard.start();
    loading.value = true;
    error.value = null;
    try {
      const result = await fetch();
      cache.set(k, result);
      if (guard.isCurrent(seq)) data.value = result;
    } catch (err) {
      if (guard.isCurrent(seq)) error.value = extractFrappeMessage(err);
    } finally {
      if (guard.isCurrent(seq)) loading.value = false;
    }
  }

  async function reload(): Promise<void> {
    clearLivestockCache();
    await load();
  }

  onMounted(() => void load());
  watch(fullKey, () => {
    if (!cache.has(fullKey())) data.value = null;
    void load();
  });
  // the 5-minute refresh (or a change elsewhere) ran: refetch, showing the old figures meanwhile
  watch(
    () => dataStore.lastRefresh,
    (_now, before) => {
      if (!before) return; // the first load after opening the app: nothing cached is older
      clearLivestockCache();
      void load();
    },
  );

  return { data, loading, error, reload };
}
