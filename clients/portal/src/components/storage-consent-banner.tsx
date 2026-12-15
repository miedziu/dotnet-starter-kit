import { useState } from "react";
import { Link } from "react-router-dom";
import { Button } from "@/components/ui/button";
import { t } from "@/locales/pl";

/**
 * Browser-storage notice (ADR-0008). Session token and language are strictly
 * necessary and stored without a choice; the referral handle is the only
 * non-essential storage, so the banner offers a real choice for it while
 * describing the necessary storage honestly. The choice is remembered in
 * localStorage under `1polska:storage-consent`.
 */
const CONSENT_KEY = "1polska:storage-consent";

export function StorageConsentBanner() {
  const [visible, setVisible] = useState(() => {
    try {
      return localStorage.getItem(CONSENT_KEY) === null;
    } catch {
      return false;
    }
  });

  if (!visible) {
    return null;
  }

  const choose = (value: "all" | "essential") => {
    try {
      localStorage.setItem(CONSENT_KEY, value);
    } catch {
      // Storage unavailable (private mode): dismiss for this session only.
    }
    setVisible(false);
  };

  return (
    <div
      role="region"
      aria-label={t("common.storageConsent.ariaLabel")}
      className="fixed inset-x-0 bottom-0 z-50 border-t border-[var(--color-border)] bg-[oklch(from_var(--color-background)_calc(l_+_0.14)_0_h/0.9)] backdrop-blur"
    >
      <div className="mx-auto flex w-full max-w-6xl flex-col gap-3 px-4 py-4 text-sm md:flex-row md:items-center md:px-6">
        <p className="flex-1 leading-relaxed">
          {t("common.storageConsent.body")}{" "}
          <Link to="/polityka-prywatnosci" className="font-medium text-[var(--color-primary)] hover:underline">
            {t("common.storageConsent.privacyLink")}
          </Link>
          .
        </p>
        <div className="flex shrink-0 gap-2">
          <Button type="button" variant="outline" size="sm" onClick={() => choose("essential")}>
            {t("common.storageConsent.essentialOnly")}
          </Button>
          <Button type="button" size="sm" onClick={() => choose("all")}>
            {t("common.storageConsent.accept")}
          </Button>
        </div>
      </div>
    </div>
  );
}
