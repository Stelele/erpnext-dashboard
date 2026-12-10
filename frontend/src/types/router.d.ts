import type { FeatureCode } from "@/constants/features";

declare module "vue-router" {
  interface RouteMeta {
    feature?: FeatureCode;
    public?: boolean;
  }
}

export {};
