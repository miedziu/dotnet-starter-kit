import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { AlertCircle, Loader2 } from "lucide-react";
import { tokenStore } from "@/auth/token-store";
import { env } from "@/env";
import { getMyCivicProfile } from "@/api/civic";
import { AuthShell } from "@/components/auth/auth-shell";
import { Button } from "@/components/ui/button";
import { t } from "@/locales/pl";

/**
 * Landing page for external sign-in. The API redirects here with the token
 * pair in the URL fragment (never sent to a server). New external users land
 * in the registration wizard to finish their Civic profile.
 */
type HashParams = {
  errorCode: string | null;
  accessToken: string | null;
  refreshToken: string | null;
};

function parseHashParams(): HashParams {
  const params = new URLSearchParams(window.location.hash.slice(1));
  const error = params.get("error");
  const accessToken = params.get("accessToken");
  const refreshToken = params.get("refreshToken");
  return {
    errorCode: error || !accessToken || !refreshToken ? (error ?? "external_login_failed") : null,
    accessToken,
    refreshToken,
  };
}

export function OAuthCallbackPage() {
  const navigate = useNavigate();
  // Capture the fragment once, on first render. Deriving the error (instead
  // of setState in an effect) avoids a cascading render, and reusing the
  // captured tokens keeps a StrictMode double-effect from re-reading the
  // hash after it has been stripped below and reporting a false failure.
  const [hash] = useState(parseHashParams);
  const errorCode = hash.errorCode;

  useEffect(() => {
    if (errorCode || !hash.accessToken || !hash.refreshToken) return;

    tokenStore.setTenant(env.defaultTenant);
    tokenStore.setTokens(hash.accessToken, hash.refreshToken);
    window.history.replaceState(null, "", window.location.pathname);

    let cancelled = false;
    getMyCivicProfile()
      .then((profile) => {
        if (!cancelled) {
          navigate(profile.isRegistrationComplete ? "/konto" : "/rejestracja", { replace: true });
        }
      })
      .catch(() => {
        if (!cancelled) navigate("/konto", { replace: true });
      });

    return () => {
      cancelled = true;
    };
  }, [navigate, errorCode, hash]);

  if (errorCode) {
    return (
      <AuthShell>
        <div className="space-y-4 text-center">
          <AlertCircle className="mx-auto size-10 text-[var(--color-destructive)]" aria-hidden />
          <h1 className="font-display text-[22px] font-semibold">{t("auth.oauth.errorTitle")}</h1>
          <p className="text-sm text-[var(--color-muted-foreground)]">
            {errorCode === "two_factor_required" ? t("auth.oauth.errorTwoFactor") : t("auth.oauth.errorGeneric")}
          </p>
          <Button asChild className="h-11 w-full text-sm font-semibold">
            <Link to="/login">{t("auth.oauth.backToLogin")}</Link>
          </Button>
        </div>
      </AuthShell>
    );
  }

  return (
    <AuthShell>
      <div className="flex items-center justify-center gap-2 py-8 text-sm text-[var(--color-muted-foreground)]">
        <Loader2 className="size-4 animate-spin" aria-hidden />
        {t("auth.oauth.processing")}
      </div>
    </AuthShell>
  );
}
