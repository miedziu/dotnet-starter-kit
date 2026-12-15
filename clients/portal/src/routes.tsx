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
import { CandidatesPage } from "@/pages/candidates";
import { CandidateDetailPage } from "@/pages/candidate-detail";
import { AboutPage } from "@/pages/about";
import { PrivacyPolicyPage } from "@/pages/privacy-policy";
import { TermsPage } from "@/pages/terms";
import { LegalPage } from "@/pages/legal";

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

const UserProfilePage = lazyNamed(() => import("@/pages/user-profile"), "UserProfilePage");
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
const PrivacySettings = lazyNamed(() => import("@/pages/settings/privacy"), "PrivacySettings", ["settings"]);

function RouteFallback() {
  const { t } = useTranslation("common");
  return (
    <div className={cn("space-y-6 ")} role="status" aria-busy="true">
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
      { path: "rejony", element: withSuspense(<UnitsPage />) },
      { path: "rejony/:kind/:code", element: withSuspense(<UnitDetailPage />) },
      { path: "okregi-wyborcze", element: <ElectoralDistrictsPage /> },
      {
        path: "okregi-wyborcze/:electoralDistrictId",
        element: withSuspense(<ElectoralDistrictDetailPage />),
      },
      { path: "postulaty", element: <ProposalsPage /> },
      { path: "postulaty/:proposalId", element: <ProposalDetailPage /> },
      { path: "kandydaci", element: <CandidatesPage /> },
      { path: "kandydaci/:candidateId", element: <CandidateDetailPage /> },
      { path: "uzytkownicy/:userName", element: withSuspense(<UserProfilePage />) },
      { path: "o-co-chodzi", element: <AboutPage /> },
      { path: "polityka-prywatnosci", element: <PrivacyPolicyPage /> },
      { path: "regulamin", element: <TermsPage /> },
      { path: "prawne", element: <LegalPage /> },
      // The whole auth flow (register, login, password reset, e-mail
      // confirmation) lives inside PublicShell too, so the main menu and
      // footer stay put on every public page — AuthShell only supplies
      // the centered card, not the chrome.
      { path: "rejestracja", element: withSuspense(<RegisterPage />) },
      { path: "login", element: withSuspense(<LoginPage />) },
      { path: "zapomniane-haslo", element: withSuspense(<ForgotPasswordPage />) },
      { path: "reset-hasla", element: withSuspense(<ResetPasswordPage />) },
      { path: "potwierdz-email", element: withSuspense(<ConfirmEmailPage />) },
      { path: "*", element: withSuspense(<NotFoundPage />) },
    ],
  },
  {
    // Referral entry point only records the referrer and forwards to
    // /rejestracja (renders null) — no visible page, so no chrome needed.
    path: "/r/:username",
    element: withSuspense(<ReferralPage />),
    errorElement: <RouteError />,
  },
  {
    element: <ProtectedRoute />,
    errorElement: <RouteError />,
    children: [
      {
        // Pathless layout: signed-in pages live at the root (/konto,
        // /ustawienia/...) with no common prefix.
        element: <AppShell />,
        errorElement: <RouteError />,
        children: [
          { path: "konto", element: withSuspense(<AppHomePage />) },
          {
            path: "ustawienia",
            element: withSuspense(<SettingsLayout />),
            children: [
              { index: true, element: <Navigate to="profil" replace /> },
              { path: "profil", element: withSuspense(<ProfileSettings />) },
              { path: "bezpieczenstwo", element: withSuspense(<SecuritySettings />) },
              { path: "prywatnosc", element: withSuspense(<PrivacySettings />) },
            ],
          },
        ],
      },
    ],
  },
]);
