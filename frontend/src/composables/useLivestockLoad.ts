import { onMounted, ref, watch, type Ref } from "vue";
import { useRouter } from "vue-router";
import { useAuthStore } from "@/stores/AuthStore";
import { useDataStore } from "@/stores/DataStore";
import { useFeatureStore } from "@/stores/FeatureStore";
import { FEATURES } from "@/constants/features";
import { useLatestCall } from "@/composables/useLatestCall";
import { extractFrappeMessage } from "@/utils/FrappeError";

/**
 * Loads one livestock page's data, again whenever the period or company changes, keeping only the
 * newest response. Leaves for the Overview when the company has no livestock feature, so the
 * livestock methods are never called on a site without them.
 */
export function useLivestockLoad<T>(fetch: () => Promise<T>): {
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

  async function reload(): Promise<void> {
    if (!authStore.url) return;
    if (!featureStore.hasFeature(FEATURES.livestock)) {
      await router.replace("/");
      return;
    }
    const seq = guard.start();
    loading.value = true;
    error.value = null;
    try {
      const result = await fetch();
      if (guard.isCurrent(seq)) data.value = result;
    } catch (err) {
      if (guard.isCurrent(seq)) error.value = extractFrappeMessage(err);
    } finally {
      if (guard.isCurrent(seq)) loading.value = false;
    }
  }

  onMounted(() => void reload());
  watch([() => authStore.company, () => authStore.url, () => dataStore.currentPeriod], () => {
    data.value = null;
    void reload();
  });

  return { data, loading, error, reload };
}
