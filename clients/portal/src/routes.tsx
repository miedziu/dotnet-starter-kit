import { lazy, Suspense, type ComponentType } from "react";
import { createBrowserRouter, Navigate, useLocation, useParams } from "react-router-dom";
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

/** Polish slug -> canonical English slug, preserving params and query. */
function LegacyRedirect({ pattern }: { pattern: string }) {
  const params = useParams();
  const { search, hash } = useLocation();
  const target = pattern.replace(/:(\w+)/g, (_, key: string) => params[key] ?? "");
  return <Navigate to={`${target}${search}${hash}`} replace />;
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
      { path: "candidates", element: <CandidatesPage /> },
      { path: "candidates/:candidateId", element: <CandidateDetailPage /> },
      { path: "about", element: <AboutPage /> },
      { path: "privacy-policy", element: <PrivacyPolicyPage /> },
      { path: "terms", element: <TermsPage /> },
      { path: "legal", element: <LegalPage /> },
      // The whole auth flow (register, login, password reset, e-mail
      // confirmation) lives inside PublicShell too, so the main menu and
      // footer stay put on every public page — AuthShell only supplies
      // the centered card, not the chrome.
      { path: "register", element: withSuspense(<RegisterPage />) },
      { path: "login", element: withSuspense(<LoginPage />) },
      { path: "forgot-password", element: withSuspense(<ForgotPasswordPage />) },
      { path: "reset-password", element: withSuspense(<ResetPasswordPage />) },
      { path: "confirm-email", element: withSuspense(<ConfirmEmailPage />) },
      { path: "*", element: withSuspense(<NotFoundPage />) },
    ],
  },
  {
    // Referral entry point only records the referrer and forwards to
    // /register (renders null) — no visible page, so no chrome needed.
    path: "/r/:username",
    element: withSuspense(<ReferralPage />),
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
              // Appearance settings were removed; keep old links working.
              { path: "appearance", element: <Navigate to="/app/settings/profile" replace /> },
              { path: "privacy", element: withSuspense(<PrivacySettings />) },
            ],
          },
        ],
      },
    ],
  },
  // Polish slugs redirect to canonical English ones (URLs/code stay English).
  { path: "/jednostki", element: <LegacyRedirect pattern="/units" /> },
  { path: "/jednostki/:kind/:code", element: <LegacyRedirect pattern="/units/:kind/:code" /> },
  { path: "/okregi-wyborcze", element: <LegacyRedirect pattern="/electoral-districts" /> },
  {
    path: "/okregi-wyborcze/:electoralDistrictId",
    element: <LegacyRedirect pattern="/electoral-districts/:electoralDistrictId" />,
  },
  { path: "/postulaty", element: <LegacyRedirect pattern="/proposals" /> },
  { path: "/postulaty/:proposalId", element: <LegacyRedirect pattern="/proposals/:proposalId" /> },
  { path: "/reprezentanci", element: <LegacyRedirect pattern="/candidates" /> },
  { path: "/reprezentanci/:candidateId", element: <LegacyRedirect pattern="/candidates/:candidateId" /> },
  { path: "/rejestracja", element: <LegacyRedirect pattern="/register" /> },
  { path: "/zaloguj", element: <LegacyRedirect pattern="/login" /> },
  { path: "/zapomniane-haslo", element: <LegacyRedirect pattern="/forgot-password" /> },
  { path: "/reset-hasla", element: <LegacyRedirect pattern="/reset-password" /> },
  { path: "/potwierdz-email", element: <LegacyRedirect pattern="/confirm-email" /> },
  { path: "/o-co-chodzi", element: <LegacyRedirect pattern="/about" /> },
  { path: "/polityka-prywatnosci", element: <LegacyRedirect pattern="/privacy-policy" /> },
  { path: "/regulamin", element: <LegacyRedirect pattern="/terms" /> },
  { path: "/prawne", element: <LegacyRedirect pattern="/legal" /> },
  { path: "/app/ustawienia", element: <LegacyRedirect pattern="/app/settings" /> },
  { path: "/app/ustawienia/profil", element: <LegacyRedirect pattern="/app/settings/profile" /> },
  { path: "/app/ustawienia/bezpieczenstwo", element: <LegacyRedirect pattern="/app/settings/security" /> },
  { path: "/app/ustawienia/wyglad", element: <LegacyRedirect pattern="/app/settings/profile" /> },
  { path: "/app/ustawienia/prywatnosc", element: <LegacyRedirect pattern="/app/settings/privacy" /> },
]);
