import { createRouter, createWebHistory } from "vue-router";

import { authGuard } from "@/guards/auth";
import { FEATURES } from "@/constants/features";

const LoginView = () => import("@/views/LoginView.vue");
const ResetPasswordView = () => import("@/views/ResetPasswordView.vue");
const OverviewView = () => import("@/views/OverviewView.vue");
const ExpensesView = () => import("@/views/ExpensesView.vue");
const SalesView = () => import("@/views/SalesView.vue");
const StockView = () => import("@/views/StockView.vue");
const RefundsView = () => import("@/views/RefundsView.vue");
const LivestockFarmView = () => import("@/views/LivestockFarmView.vue");
const LivestockPerformanceView = () => import("@/views/LivestockPerformanceView.vue");
const LivestockBatchesView = () => import("@/views/LivestockBatchesView.vue");
const LivestockBatchView = () => import("@/views/LivestockBatchView.vue");

export const router = createRouter({
  routes: [
    {
      path: "/login",
      name: "Login",
      component: LoginView,
      meta: { public: true },
      beforeEnter: authGuard,
    },
    {
      path: "/reset-password",
      name: "ResetPassword",
      component: ResetPasswordView,
      meta: { public: true },
      beforeEnter: authGuard,
    },
    {
      path: "/",
      name: "Overview",
      beforeEnter: authGuard,
      component: OverviewView,
    },
    {
      path: "/expenses",
      name: "Expenses",
      beforeEnter: authGuard,
      meta: { feature: FEATURES.expense },
      component: ExpensesView,
    },
    {
      path: "/sales",
      name: "Sales",
      beforeEnter: authGuard,
      meta: { feature: FEATURES.sales },
      component: SalesView,
    },
    {
      path: "/stock",
      name: "Stock",
      beforeEnter: authGuard,
      meta: { feature: FEATURES.stock },
      component: StockView,
    },
    {
      path: "/refunds",
      name: "Refunds",
      beforeEnter: authGuard,
      meta: { feature: FEATURES.refund },
      component: RefundsView,
    },
    {
      path: "/livestock",
      name: "LivestockFarm",
      beforeEnter: authGuard,
      meta: { feature: FEATURES.livestock },
      component: LivestockFarmView,
    },
    {
      path: "/livestock/performance",
      name: "LivestockPerformance",
      beforeEnter: authGuard,
      meta: { feature: FEATURES.livestock },
      component: LivestockPerformanceView,
    },
    {
      path: "/livestock/batches",
      name: "LivestockBatches",
      beforeEnter: authGuard,
      meta: { feature: FEATURES.livestock },
      component: LivestockBatchesView,
    },
    {
      path: "/livestock/batches/:batch",
      name: "LivestockBatch",
      beforeEnter: authGuard,
      meta: { feature: FEATURES.livestock },
      component: LivestockBatchView,
    },
    {
      path: "/:pathMatch(.*)*",
      redirect: "/",
    },
  ],
  history: createWebHistory(),
});