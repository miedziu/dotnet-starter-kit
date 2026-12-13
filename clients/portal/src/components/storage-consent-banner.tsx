import { useState } from "react";
import { Link } from "react-router-dom";
import { Button } from "@/components/ui/button";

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
      aria-label="Informacja o przechowywaniu w przeglądarce"
      className="fixed inset-x-0 bottom-0 z-50 border-t border-[var(--color-border)] bg-[var(--color-background)]/95 backdrop-blur"
    >
      <div className="mx-auto flex w-full max-w-6xl flex-col gap-3 px-4 py-4 text-sm md:flex-row md:items-center md:px-6">
        <p className="flex-1 leading-relaxed">
          Serwis przechowuje w Twojej przeglądarce dane niezbędne do logowania
          i zapamiętania języka. Za zgodą możemy też dłużej przechowywać dane
          o odwiedzonych linkach polecających. Szczegóły:{" "}
          <Link to="/privacy-policy" className="font-medium text-[var(--color-primary)] hover:underline">
            polityka prywatności
          </Link>
          .
        </p>
        <div className="flex shrink-0 gap-2">
          <Button type="button" variant="outline" size="sm" onClick={() => choose("essential")}>
            Tylko niezbędne
          </Button>
          <Button type="button" size="sm" onClick={() => choose("all")}>
            Akceptuję
          </Button>
        </div>
      </div>
    </div>
  );
}
