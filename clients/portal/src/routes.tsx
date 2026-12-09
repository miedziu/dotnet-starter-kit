import { lazy, Suspense, type ComponentType } from "react";
import { createBrowserRouter, Navigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { PublicShell } from "@/components/layout/public-shell";
import { AppShell } from "@/components/layout/app-shell";
import { ProtectedRoute } from "@/auth/protected-route";
import { RouteError } from "@/components/route-error";
import { Skeleton } from "@/components/ui/skeleton";
import { cn } from "@/lib/cn";
import { loadNamespaces, type LazyNamespace } from "@/i18n";
import { HomePage } from "@/pages/home";
import { ElectoralDistrictsPage } from "@/pages/electoral-districts";
import { ProposalsPage } from "@/pages/proposals";
import { ProposalDetailPage } from "@/pages/proposal-detail";
import { RepresentativesPage } from "@/pages/representatives";
import { RepresentativeDetailPage } from "@/pages/representative-detail";

// Only the account area and the realtime-heavy unit pages are lazy: the public
// browse pages are the first paint and must not wait on an extra chunk.
function lazyNamed<T extends Record<string, unknown>, K extends keyof T>(
  importer: () => Promise<T>,
  name: K,
  namespaces: readonly LazyNamespace[] = [],
) {
  return lazy(async () => {
    const [mod] = await Promise.all([importer(), loadNamespaces(namespaces)]);
    return { default: mod[name] as ComponentType<unknown> };
  });
}

const LoginPage = lazyNamed(() => import("@/pages/login"), "LoginPage");
const RegisterPage = lazyNamed(() => import("@/pages/register"), "RegisterPage");
const ReferralPage = lazyNamed(() => import("@/pages/referral"), "ReferralPage");
const ForgotPasswordPage = lazyNamed(() => import("@/pages/auth/forgot-password"), "ForgotPasswordPage");
const ResetPasswordPage = lazyNamed(() => import("@/pages/auth/reset-password"), "ResetPasswordPage");
const ConfirmEmailPage = lazyNamed(() => import("@/pages/auth/confirm-email"), "ConfirmEmailPage");
const AppHomePage = lazyNamed(() => import("@/pages/app-home"), "AppHomePage");
const NotFoundPage = lazyNamed(() => import("@/pages/not-found"), "NotFoundPage");
const UnitsPage = lazyNamed(() => import("@/pages/units"), "UnitsPage");
const UnitDetailPage = lazyNamed(() => import("@/pages/unit-detail"), "UnitDetailPage");
const ElectoralDistrictDetailPage = lazyNamed(
  () => import("@/pages/electoral-district-detail"),
  "ElectoralDistrictDetailPage",
);
const SettingsLayout = lazyNamed(() => import("@/pages/settings/settings-layout"), "SettingsLayout", ["settings"]);
const ProfileSettings = lazyNamed(() => import("@/pages/settings/profile"), "ProfileSettings", ["settings", "files"]);
const SecuritySettings = lazyNamed(() => import("@/pages/settings/security"), "SecuritySettings", ["settings"]);
const AppearanceSettings = lazyNamed(() => import("@/pages/settings/appearance"), "AppearanceSettings", ["settings"]);

function RouteFallback() {
  const { t } = useTranslation("common");
  return (
    <div className={cn("space-y-6 fsh-enter")} role="status" aria-busy="true">
      <span className="sr-only">{t("list.loading")}</span>
      <Skeleton className="h-3 w-24" />
      <Skeleton className="h-8 w-64" />
      <Skeleton className="h-32 w-full rounded-[20px]" />
    </div>
  );
}

function withSuspense(node: React.ReactNode) {
  return <Suspense fallback={<RouteFallback />}>{node}</Suspense>;
}

export const router = createBrowserRouter([
  {
    element: <PublicShell />,
    errorElement: <RouteError />,
    children: [
      { index: true, element: <HomePage /> },
      { path: "units", element: withSuspense(<UnitsPage />) },
      { path: "units/:kind/:code", element: withSuspense(<UnitDetailPage />) },
      { path: "electoral-districts", element: <ElectoralDistrictsPage /> },
      {
        path: "electoral-districts/:electoralDistrictId",
        element: withSuspense(<ElectoralDistrictDetailPage />),
      },
      { path: "proposals", element: <ProposalsPage /> },
      { path: "proposals/:proposalId", element: <ProposalDetailPage /> },
      { path: "representatives", element: <RepresentativesPage /> },
      { path: "representatives/:representativeId", element: <RepresentativeDetailPage /> },
    ],
  },
  {
    path: "/register",
    element: withSuspense(<RegisterPage />),
    errorElement: <RouteError />,
  },
  {
    path: "/r/:username",
    element: withSuspense(<ReferralPage />),
    errorElement: <RouteError />,
  },
  {
    path: "/login",
    element: withSuspense(<LoginPage />),
    errorElement: <RouteError />,
  },
  {
    path: "/forgot-password",
    element: withSuspense(<ForgotPasswordPage />),
    errorElement: <RouteError />,
  },
  {
    path: "/reset-password",
    element: withSuspense(<ResetPasswordPage />),
    errorElement: <RouteError />,
  },
  {
    path: "/confirm-email",
    element: withSuspense(<ConfirmEmailPage />),
    errorElement: <RouteError />,
  },
  {
    element: <ProtectedRoute />,
    errorElement: <RouteError />,
    children: [
      {
        path: "/app",
        element: <AppShell />,
        errorElement: <RouteError />,
        children: [
          { index: true, element: withSuspense(<AppHomePage />) },
          {
            path: "settings",
            element: withSuspense(<SettingsLayout />),
            children: [
              { index: true, element: <Navigate to="profile" replace /> },
              { path: "profile", element: withSuspense(<ProfileSettings />) },
              { path: "security", element: withSuspense(<SecuritySettings />) },
              { path: "appearance", element: withSuspense(<AppearanceSettings />) },
            ],
          },
        ],
      },
    ],
  },
  { path: "*", element: withSuspense(<NotFoundPage />) },
]);
