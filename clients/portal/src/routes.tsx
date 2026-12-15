import { lazy, type ComponentType } from "react";
import { createBrowserRouter, Navigate } from "react-router-dom";
import { PublicShell } from "@/components/layout/public-shell";
import { AppShell } from "@/components/layout/app-shell";
import { ProtectedRoute } from "@/auth/protected-route";
import { RouteError } from "@/components/route-error";
import { SuspenseRoute } from "@/components/route-fallback";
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
const OAuthCallbackPage = lazyNamed(() => import("@/pages/oauth-callback"), "OAuthCallbackPage");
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


export const router = createBrowserRouter([
  {
    element: <PublicShell />,
    errorElement: <RouteError />,
    children: [
      { index: true, element: <HomePage /> },
      { path: "rejony", element: <SuspenseRoute><UnitsPage /></SuspenseRoute> },
      { path: "rejony/:kind/:code", element: <SuspenseRoute><UnitDetailPage /></SuspenseRoute> },
      { path: "okregi-wyborcze", element: <ElectoralDistrictsPage /> },
      {
        path: "okregi-wyborcze/:electoralDistrictId",
        element: <SuspenseRoute><ElectoralDistrictDetailPage /></SuspenseRoute>,
      },
      { path: "postulaty", element: <ProposalsPage /> },
      { path: "postulaty/:proposalId", element: <ProposalDetailPage /> },
      { path: "kandydaci", element: <CandidatesPage /> },
      { path: "kandydaci/:candidateId", element: <CandidateDetailPage /> },
      { path: "uzytkownicy/:userName", element: <SuspenseRoute><UserProfilePage /></SuspenseRoute> },
      { path: "o-co-chodzi", element: <AboutPage /> },
      { path: "polityka-prywatnosci", element: <PrivacyPolicyPage /> },
      { path: "regulamin", element: <TermsPage /> },
      { path: "prawne", element: <LegalPage /> },
      // The whole auth flow (register, login, password reset, e-mail
      // confirmation) lives inside PublicShell too, so the main menu and
      // footer stay put on every public page — AuthShell only supplies
      // the centered card, not the chrome.
      { path: "rejestracja", element: <SuspenseRoute><RegisterPage /></SuspenseRoute> },
      { path: "login", element: <SuspenseRoute><LoginPage /></SuspenseRoute> },
      { path: "zaloguj-oauth", element: <SuspenseRoute><OAuthCallbackPage /></SuspenseRoute> },
      { path: "zapomniane-haslo", element: <SuspenseRoute><ForgotPasswordPage /></SuspenseRoute> },
      { path: "reset-hasla", element: <SuspenseRoute><ResetPasswordPage /></SuspenseRoute> },
      { path: "potwierdz-email", element: <SuspenseRoute><ConfirmEmailPage /></SuspenseRoute> },
      { path: "*", element: <SuspenseRoute><NotFoundPage /></SuspenseRoute> },
    ],
  },
  {
    // Referral entry point only records the referrer and forwards to
    // /rejestracja (renders null) — no visible page, so no chrome needed.
    path: "/r/:username",
    element: <SuspenseRoute><ReferralPage /></SuspenseRoute>,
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
          { path: "konto", element: <SuspenseRoute><AppHomePage /></SuspenseRoute> },
          {
            path: "ustawienia",
            element: <SuspenseRoute><SettingsLayout /></SuspenseRoute>,
            children: [
              { index: true, element: <Navigate to="profil" replace /> },
              { path: "profil", element: <SuspenseRoute><ProfileSettings /></SuspenseRoute> },
              { path: "bezpieczenstwo", element: <SuspenseRoute><SecuritySettings /></SuspenseRoute> },
              { path: "prywatnosc", element: <SuspenseRoute><PrivacySettings /></SuspenseRoute> },
            ],
          },
        ],
      },
    ],
  },
]);
