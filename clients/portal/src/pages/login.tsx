import { useState, type FormEvent } from "react";
import { Link, Navigate, useLocation, useNavigate } from "react-router-dom";
import { AlertCircle, ArrowRight, Eye, EyeOff, Loader2, TimerOff } from "lucide-react";
import { useQuery } from "@tanstack/react-query";
import { useAuth } from "@/auth/use-auth";
import {
  externalLoginUrl,
  getExternalProviders,
  isTwoFactorInvalidError,
  isTwoFactorRequiredError,
} from "@/auth/api";
import { consumeSignedOutReason } from "@/auth/inactivity";
import { checkReferralHighlight } from "@/hooks/use-referral";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { AuthShell } from "@/components/auth/auth-shell";
import { TwoFactorStep } from "@/components/auth/two-factor-step";
import { ApiRequestError } from "@/lib/api-client";
import { cn } from "@/lib/cn";
import { env } from "@/env";
import { t } from "@/locales/pl";

type LocationState = { from?: { pathname: string } };
type Credentials = { email: string; password: string; tenant: string };

// ────────────────────────────────────────────────────────────────────────
// Login — dentalOS "welcome back" card on rose+saffron atmospheric orbs
// (chrome supplied by AuthShell, shared with the rest of the auth flow).
// Tenant is fixed to the platform tenant (`root` via runtime config) and not
// shown; users only see Email + Password.
// ────────────────────────────────────────────────────────────────────────

export function LoginPage() {
  const { isAuthenticated, login } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const from = (location.state as LocationState | null)?.from?.pathname ?? "/";

  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const tenant = env.defaultTenant;
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [showPassword, setShowPassword] = useState(false);
  // Surface why the previous session ended (read-and-clear, one-shot):
  // consumed once on mount by the lazy initializer.
  const [signedOutForInactivity] = useState(() => consumeSignedOutReason() === "inactivity");
  const notice = signedOutForInactivity ? t("auth.login.inactivityNotice") : null;
  // Second factor. When the token call answers Identity.TwoFactorRequired the
  // credentials move here (component memory only — never storage) so the code
  // step can repeat the call with them. Cleared on back, on success, and with
  // the component on unmount.
  const providersQuery = useQuery({
    queryKey: ["identity", "external-providers"],
    queryFn: getExternalProviders,
    retry: false,
  });
  const externalProviders = providersQuery.data ?? [];

  const [pending, setPending] = useState<Credentials | null>(null);
  const [code, setCode] = useState("");
  const [codeError, setCodeError] = useState<string | null>(null);

  if (isAuthenticated) {
    return <Navigate to={from} replace />;
  }

  const errorMessage = (err: unknown) =>
    err instanceof ApiRequestError
      ? err.problem?.detail ?? err.problem?.title ?? err.message
      : err instanceof Error
        ? err.message
        : t("auth.login.errorFallback");

  const performLogin = async (creds: Credentials) => {
    setError(null);
    setSubmitting(true);
    try {
      await login(creds);
      navigate(checkReferralHighlight() ? "/ustawienia/profil" : from, { replace: true });
    } catch (err) {
      if (isTwoFactorRequiredError(err)) {
        // Right password, 2FA on: hold the credentials for the retry and drop
        // the password from the form field.
        setPending(creds);
        setPassword("");
        setShowPassword(false);
        setCode("");
        setCodeError(null);
        return;
      }
      setError(errorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  // Credentials + code ride in as one argument, read when the call is made,
  // not from state a pending request could see change underneath it.
  const verifyCode = async (attempt: Credentials & { twoFactorCode: string }) => {
    setCodeError(null);
    setSubmitting(true);
    try {
      await login(attempt);
      setPending(null);
      setCode("");
      navigate(checkReferralHighlight() ? "/ustawienia/profil" : from, { replace: true });
    } catch (err) {
      setCode("");
      setCodeError(isTwoFactorInvalidError(err) ? t("auth.twoFactor.invalidCode") : errorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  const onBackToPassword = () => {
    setPending(null);
    setCode("");
    setCodeError(null);
    setError(null);
  };

  const onSubmit = async (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    await performLogin({ email, password, tenant });
  };

  return (
    <>
      <AuthShell>
        {pending ? (
          <TwoFactorStep
            email={pending.email}
            code={code}
            onCodeChange={setCode}
            onSubmit={() => void verifyCode({ ...pending, twoFactorCode: code })}
            onBack={onBackToPassword}
            submitting={submitting}
            error={codeError}
          />
        ) : (
          <>
            <div className="mb-6 sm:mb-8">
              <h1 className="mb-1.5 font-display text-[22px] font-semibold tracking-tight text-[var(--color-foreground)]">
                {t("auth.login.title")}
              </h1>
              <p className="text-sm text-[var(--color-muted-foreground)]">
                {t("auth.login.subtitle")}
              </p>
            </div>

            {notice && (
              <div
                role="status"
                className="mb-5 flex items-start gap-2 rounded-lg border border-[var(--color-border)] bg-[var(--color-muted)] px-3 py-2.5 text-sm leading-snug text-[var(--color-muted-foreground)] "
              >
                <TimerOff className="mt-0.5 size-3.5 shrink-0 text-[var(--color-muted-foreground)]" />
                <span>{notice}</span>
              </div>
            )}

            <form
              onSubmit={onSubmit}
              className="space-y-5"
              noValidate
              aria-describedby={error ? "login-error" : undefined}
            >
              {/* Tenant is fixed to the platform tenant (single-tenant
                  deployment) and deliberately not shown to users. */}
              <div className="space-y-1.5">
                <Label
                  htmlFor="email"
                  className="block text-xs font-semibold uppercase tracking-wider text-[var(--color-muted-foreground)]"
                >
                  {t("auth.login.email")}
                </Label>
                <Input
                  id="email"
                  type="email"
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                  placeholder={t("auth.login.emailPlaceholder")}
                  autoComplete="email"
                  required
                  aria-invalid={error ? true : undefined}
                  className="h-11 text-sm"
                />
              </div>

              <div className="space-y-1.5">
                <div className="flex items-center justify-between">
                  <Label
                    htmlFor="password"
                    className="text-xs font-semibold uppercase tracking-wider text-[var(--color-muted-foreground)]"
                  >
                    {t("auth.login.password")}
                  </Label>
                  <Link
                    to="/zapomniane-haslo"
                    className="text-xs font-medium text-[var(--color-muted-foreground)] underline-offset-4 transition-colors hover:text-[var(--color-primary)] hover:underline"
                  >
                    {t("auth.login.forgot")}
                  </Link>
                </div>
                <div className="relative">
                  <Input
                    id="password"
                    type={showPassword ? "text" : "password"}
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                    placeholder={t("auth.login.passwordPlaceholder")}
                    autoComplete="current-password"
                    required
                    aria-invalid={error ? true : undefined}
                    className="h-11 pr-11 text-sm"
                  />
                  <button
                    type="button"
                    onClick={() => setShowPassword((v) => !v)}
                    aria-label={showPassword ? t("auth.login.hidePassword") : t("auth.login.showPassword")}
                    className="absolute right-3.5 top-1/2 grid h-6 w-6 -translate-y-1/2 cursor-pointer place-items-center rounded text-[var(--color-muted-foreground)] transition-colors hover:text-[var(--color-foreground)] focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[var(--color-ring)]"
                  >
                    {showPassword ? <EyeOff className="size-4" /> : <Eye className="size-4" />}
                  </button>
                </div>
              </div>

              {error && (
                <div
                  id="login-error"
                  role="alert"
                  className={cn(
                    "flex items-start gap-2 rounded-lg border px-3 py-2 text-sm",
                    "border-[oklch(from_var(--color-destructive)_l_c_h_/_0.30)]",
                    "bg-[oklch(from_var(--color-destructive)_l_c_h_/_0.06)]",
                    "text-[var(--color-destructive)]",
                  )}
                >
                  <AlertCircle className="mt-0.5 size-4 shrink-0" />
                  <span className="leading-snug">{error}</span>
                </div>
              )}

              <div className="pt-1.5">
                <Button
                  type="submit"
                  disabled={submitting || !email || !password || !tenant}
                  className="group h-11 w-full text-sm font-semibold"
                >
                  {submitting ? (
                    <>
                      <Loader2 className="size-4 animate-spin" />
                      <span>{t("auth.login.submitting")}</span>
                    </>
                  ) : (
                    <>
                      <span>{t("auth.login.submit")}</span>
                      <ArrowRight className="size-[14px] opacity-60 transition-all duration-200 group-hover:translate-x-0.5 group-hover:opacity-100" />
                    </>
                  )}
                </Button>
              </div>
            </form>

            {externalProviders.length > 0 ? (
              <div className="mt-6">
                <div className="flex items-center gap-3 text-xs text-[var(--color-muted-foreground)]">
                  <span className="h-px flex-1 bg-[var(--color-border)]" aria-hidden />
                  {t("auth.login.orContinueWith")}
                  <span className="h-px flex-1 bg-[var(--color-border)]" aria-hidden />
                </div>
                <div className="mt-4 space-y-2">
                  {externalProviders.map((provider) => (
                    <Button
                      key={provider.id}
                      type="button"
                      variant="outline"
                      className="h-11 w-full text-sm font-semibold"
                      onClick={() => {
                        const returnUrl = `${window.location.origin}/zaloguj-oauth`;
                        window.location.href = externalLoginUrl(provider.id, returnUrl);
                      }}
                    >
                      {t("auth.login.continueWith", { provider: provider.displayName })}
                    </Button>
                  ))}
                </div>
              </div>
            ) : null}
          </>
        )}
      </AuthShell>
    </>
  );
}
