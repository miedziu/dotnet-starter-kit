import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { AlertCircle, Loader2 } from "lucide-react";
import { tokenStore } from "@/auth/token-store";
import { env } from "@/env";
import { getMyCivicProfile } from "@/api/civic";
import { AuthShell } from "@/components/auth/auth-shell";
import { Button } from "@/components/ui/button";

/**
 * Landing page for external sign-in. The API redirects here with the token
 * pair in the URL fragment (never sent to a server). New external users land
 * in the registration wizard to finish their Civic profile.
 */
export function OAuthCallbackPage() {
  const { t } = useTranslation("auth");
  const navigate = useNavigate();
  const [errorCode, setErrorCode] = useState<string | null>(null);

  useEffect(() => {
    const params = new URLSearchParams(window.location.hash.slice(1));
    const error = params.get("error");
    const accessToken = params.get("accessToken");
    const refreshToken = params.get("refreshToken");

    if (error || !accessToken || !refreshToken) {
      setErrorCode(error ?? "external_login_failed");
      return;
    }

    tokenStore.setTenant(env.defaultTenant);
    tokenStore.setTokens(accessToken, refreshToken);
    window.history.replaceState(null, "", window.location.pathname);

    getMyCivicProfile()
      .then((profile) => {
        navigate(profile.isRegistrationComplete ? "/konto" : "/rejestracja", { replace: true });
      })
      .catch(() => {
        navigate("/konto", { replace: true });
      });
  }, [navigate]);

  if (errorCode) {
    return (
      <AuthShell>
        <div className="space-y-4 text-center">
          <AlertCircle className="mx-auto size-10 text-[var(--color-destructive)]" aria-hidden />
          <h1 className="font-display text-[22px] font-semibold">{t("oauth.errorTitle")}</h1>
          <p className="text-sm text-[var(--color-muted-foreground)]">
            {errorCode === "two_factor_required" ? t("oauth.errorTwoFactor") : t("oauth.errorGeneric")}
          </p>
          <Button asChild className="h-11 w-full text-sm font-semibold">
            <Link to="/login">{t("oauth.backToLogin")}</Link>
          </Button>
        </div>
      </AuthShell>
    );
  }

  return (
    <AuthShell>
      <div className="flex items-center justify-center gap-2 py-8 text-sm text-[var(--color-muted-foreground)]">
        <Loader2 className="size-4 animate-spin" aria-hidden />
        {t("oauth.processing")}
      </div>
    </AuthShell>
  );
}
