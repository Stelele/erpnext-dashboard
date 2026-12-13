import { readonly, ref, type Ref } from "vue";

const root = document.documentElement;
const isDark = ref(root.classList.contains("dark"));

new MutationObserver(() => {
  isDark.value = root.classList.contains("dark");
}).observe(root, { attributes: true, attributeFilter: ["class"] });

/**
 * Whether the page is in dark mode, read from the `dark` class on <html>.
 *
 * Only reads it: Nuxt UI's plugin and the company theme set the class. vueuse's
 * useColorMode, called per card, rewrote <html> twice on every mount and forced a
 * full-page style recalc each time, which made page switches slow.
 */
export function useIsDark(): Readonly<Ref<boolean>> {
  return readonly(isDark);
}
