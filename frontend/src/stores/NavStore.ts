import { defineStore } from "pinia";
import { computed } from "vue";
import { router } from "@/routes";
import { useFeatureStore } from "@/stores/FeatureStore";
import { FEATURES, type FeatureCode } from "@/constants/features";

interface NavRegistryItem {
  label: string;
  icon: string;
  to: string;
  feature?: FeatureCode;
}

const NAV_REGISTRY: NavRegistryItem[] = [
  { label: "Overview", icon: "i-lucide-layout-dashboard", to: "/" },
  { label: "Sales", icon: "i-lucide-shopping-cart", to: "/sales", feature: FEATURES.sales },
  { label: "Stock", icon: "i-lucide-package", to: "/stock", feature: FEATURES.stock },
  { label: "Expenses", icon: "i-lucide-receipt", to: "/expenses", feature: FEATURES.expense },
  { label: "Refunds", icon: "i-lucide-undo-2", to: "/refunds", feature: FEATURES.refund },
  { label: "Farm", icon: "i-lucide-bird", to: "/livestock", feature: FEATURES.livestock },
  { label: "Performance", icon: "i-lucide-trending-up", to: "/livestock/performance", feature: FEATURES.livestock },
  { label: "Batches", icon: "i-lucide-layers", to: "/livestock/batches", feature: FEATURES.livestock },
];

export const useNavStore = defineStore("navStore", () => {
  const featureStore = useFeatureStore();

  const visible = computed(() =>
    NAV_REGISTRY.filter((item) => !item.feature || featureStore.hasFeature(item.feature)),
  );

  // The item whose path is the longest prefix of the current route, so /livestock/batches/X
  // highlights Batches, not Farm.
  const activeTo = computed(() => {
    const path = router.currentRoute.value.path;
    const matches = visible.value.filter((item) =>
      item.to === "/" ? path === "/" : path === item.to || path.startsWith(`${item.to}/`),
    );
    return matches.sort((a, b) => b.to.length - a.to.length)[0]?.to;
  });

  // Emits plain navigation items (the registry-only `feature` key is stripped).
  const navItems = computed(() =>
    visible.value.map(
      // eslint-disable-next-line @typescript-eslint/no-unused-vars
      ({ feature, ...rest }) => ({ ...rest, active: rest.to === activeTo.value }),
    ),
  );

  return {
    navItems,
  };
});
