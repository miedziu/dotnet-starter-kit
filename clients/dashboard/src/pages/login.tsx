
import { useState, type FormEvent } from "react";
import { Link, Navigate, useLocation, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { AlertCircle, ArrowRight, Eye, EyeOff, Loader2, TimerOff } from "lucide-react";
import { useAuth } from "@/auth/use-auth";
import { isTwoFactorInvalidError, isTwoFactorRequiredError } from "@/auth/api";
import { consumeSignedOutReason } from "@/auth/inactivity";
import { AuthShell } from "@/components/auth/auth-shell";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { env } from "@/env";
import { checkReferralHighlight } from "@/hooks/use-referral";
import { TwoFactorStep } from "@/components/auth/two-factor-step";
import { ApiRequestError } from "@/lib/api-client";
import { cn } from "@/lib/cn";

type LocationState = { from?: { pathname: string } };
type Credentials = { email: string; password: string; tenant?: string };

// Field-level errors from FluentValidation are keyed by property name
type FieldErrors = Record<string, string[] | undefined>;

// Extract field errors from ApiRequestError (FluentValidation ValidationException)
function extractFieldErrors(err: unknown): FieldErrors | undefined {
  if (err instanceof ApiRequestError && err.problem?.errors) {
    return err.problem.errors as FieldErrors;
  }
  return undefined;
}

// Get the first error message for a field (for inline display)
function getFieldError(errors: FieldErrors | null, field: string): string | undefined {
  return errors?.[field]?.[0];
}

// ────────────────────────────────────────────────────────────────────────
// Login — dentalOS "welcome back" card on rose+saffron atmospheric orbs
// (chrome supplied by AuthShell, shared with the rest of the auth flow).
// FSH stays multi-tenant, so the Tenant field leads the form; Email +
// Password follow. The demo picker ("Step into any role") signs in
// instantly and is gated on the runtime demoMode flag — on in staging,
// off in production.
// ────────────────────────────────────────────────────────────────────────

export function LoginPage() {
  const { t } = useTranslation("auth");
  const { isAuthenticated, login } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const from = (location.state as LocationState | null)?.from?.pathname ?? "/";

  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({});
  const [showPassword, setShowPassword] = useState(false);
  // Surface why the previous session ended (read-and-clear, one-shot):
  // consumed once on mount by the lazy initializer.
  const [signedOutForInactivity] = useState(() => consumeSignedOutReason() === "inactivity");
  const notice = signedOutForInactivity ? t("login.inactivityNotice") : null;
  // Second factor. When the token call answers Identity.TwoFactorRequired the
  // credentials move here (component memory only — never storage) so the code
  // step can repeat the call with them. Cleared on back, on success, and with
  // the component on unmount.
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
        : t("login.errorFallback");

  const performLogin = async (creds: Credentials) => {
    setError(null);
    setFieldErrors({});
    setSubmitting(true);
    try {
      await login({
        email: creds.email,
        password: creds.password,
      });
      // Wait for React to process the authentication state update
      // before navigating. This ensures isAuthenticated is true
      // when we navigate to protected routes like /settings/profile.
      await new Promise((resolve) => setTimeout(resolve, 1));

      // Redirect to profile if user has a pending referral highlight
      const hasReferralHighlight = checkReferralHighlight();
      if (hasReferralHighlight) {
        navigate("/settings/profile", { replace: true });
      } else {
        navigate(from, { replace: true });
      }
    } catch (err) {
      const fieldErrs = extractFieldErrors(err);
      setFieldErrors(fieldErrs ?? {});

      const message =
        err instanceof ApiRequestError
          ? err.problem?.detail ?? err.problem?.title ?? err.message
          : err instanceof Error
          ? err.message
          : "Login failed";
      setError(message);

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
      setError(errorMessage(err))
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
      navigate(from, { replace: true });
    } catch (err) {
      setCode("");
      setCodeError(isTwoFactorInvalidError(err) ? t("twoFactor.invalidCode") : errorMessage(err));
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
    await performLogin({ email, password });
  };

  return (
    <>
      <AuthShell
        footer={
          <span>
            Don't have an account?{" "}
            <Link
              to="/register"
              className="text-[var(--color-foreground)] underline-offset-4 hover:underline"
            >
              Create one
            </Link>
          </span>
        }
      >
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
                {t("login.title")}
              </h1>
              <p className="text-[13px] text-[var(--color-muted-foreground)]">
                {t("login.subtitle")}
              </p>
            </div>


            {notice && (
              <div
                role="status"
                className="mb-5 flex items-start gap-2 rounded-lg border border-[var(--color-border)] bg-[var(--color-muted)] px-3 py-2.5 text-[12.5px] leading-snug text-[var(--color-muted-foreground)] fsh-enter"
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
              <div className="space-y-1.5">
                <Label
                  htmlFor="email"
                  className="block text-[11.5px] font-semibold uppercase tracking-wider text-[var(--color-muted-foreground)]"
                >
                  {t("login.email")}
                </Label>
                <Input
                  id="email"
                  type="email"
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                  placeholder={t("login.emailPlaceholder")}
                  autoComplete="email"
                  required
                  aria-invalid={!!getFieldError(fieldErrors, "Email")}
                  // aria-invalid={error ? true : undefined}
                  className="h-11 text-[14px]"
                />
                {getFieldError(fieldErrors, "Email") && (
                  <p className="text-[11.5px] text-[var(--color-destructive)]" role="alert">
                    {getFieldError(fieldErrors, "Email")}
                  </p>
                )}
              </div>

              <div className="space-y-1.5">
                <div className="flex items-center justify-between">
                  <Label
                    htmlFor="password"
                    className="text-[11.5px] font-semibold uppercase tracking-wider text-[var(--color-muted-foreground)]"
                  >
                    {t("login.password")}
                  </Label>
                  <Link
                    to="/forgot-password"
                    className="text-[11px] font-medium text-[var(--color-muted-foreground)] underline-offset-4 transition-colors hover:text-[var(--color-primary)] hover:underline"
                  >
                    {t("login.forgot")}
                  </Link>
                </div>
                <div className="relative">
                  <Input
                    id="password"
                    type={showPassword ? "text" : "password"}
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                    placeholder={t("login.passwordPlaceholder")}
                    autoComplete="current-password"
                    required
                    aria-invalid={!!getFieldError(fieldErrors, "Password")}
                    //aria-invalid={error ? true : undefined}
                    className="h-11 pr-11 text-[14px]"
                  />
                  <button
                    type="button"
                    onClick={() => setShowPassword((v) => !v)}
                    aria-label={showPassword ? t("login.hidePassword") : t("login.showPassword")}
                    className="absolute right-3.5 top-1/2 grid h-6 w-6 -translate-y-1/2 cursor-pointer place-items-center rounded text-[var(--color-muted-foreground)] transition-colors hover:text-[var(--color-foreground)] focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[var(--color-ring)]"
                  >
                    {showPassword ? <EyeOff className="size-4" /> : <Eye className="size-4" />}
                  </button>
                </div>

            {getFieldError(fieldErrors, "Password") && (
              <p className="text-[11.5px] text-[var(--color-destructive)]" role="alert">
                {getFieldError(fieldErrors, "Password")}
              </p>
            )}
              </div>

              {error && (
                <div
                  id="login-error"
                  role="alert"
                  className={cn(
                    "fsh-enter flex items-start gap-2 rounded-lg border px-3 py-2 text-sm",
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
                  disabled={submitting || !email || !password}
                  className="group h-11 w-full text-[14px] font-semibold"
                >
                  {submitting ? (
                    <>
                      <Loader2 className="size-4 animate-spin" />
                      <span>{t("login.submitting")}</span>
                    </>
                  ) : (
                    <>
                      <span>{t("login.submit")}</span>
                      <ArrowRight className="size-[14px] opacity-60 transition-all duration-200 group-hover:translate-x-0.5 group-hover:opacity-100" />
                    </>
                  )}
                </Button>
              </div>
            </form>
          </>
        )}
      </AuthShell>
    </>
  );
}