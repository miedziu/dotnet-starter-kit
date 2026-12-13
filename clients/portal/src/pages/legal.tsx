import { Link } from "react-router-dom";
import { ArrowRight, FileText, ShieldCheck } from "lucide-react";

/**
 * Legal hub: one index page for the two separate legal documents. The terms
 * and the privacy policy stay their own documents (separate versions and
 * acceptance records); this page only collects the links.
 */
export function LegalPage() {
  return (
    <div className="mx-auto w-full max-w-3xl px-4 py-12 md:px-6">
      <p className="text-xs font-semibold uppercase tracking-[0.18em] text-[var(--color-muted-foreground)]">
        1Polska
      </p>
      <h1 className="mt-3 font-display text-3xl font-semibold tracking-tight md:text-4xl">
        Informacje prawne
      </h1>
      <p className="mt-3 text-base leading-relaxed text-[var(--color-muted-foreground)]">
        Zasady korzystania z serwisu i przetwarzania danych osobowych opisują dwa osobne
        dokumenty: regulamin serwisu oraz politykę prywatności. Każdy jest dostępny poniżej
        w pełnej wersji.
      </p>

      <div className="mt-8 grid gap-4 sm:grid-cols-2">
        <Link
          to="/regulamin"
          className="group rounded-xl border border-[var(--color-border)] p-5 transition-colors hover:border-[var(--color-primary)]"
        >
          <FileText className="size-6 text-[var(--color-primary)]" aria-hidden />
          <h2 className="mt-3 font-display text-xl font-semibold tracking-tight">
            Regulamin serwisu
          </h2>
          <p className="mt-1 text-sm leading-relaxed text-[var(--color-muted-foreground)]">
            Zasady korzystania z serwisu: konta, kandydaci, propozycje, głosowanie, czaty,
            moderacja oraz punkty poleceń i reputacja.
          </p>
          <span className="mt-3 inline-flex items-center gap-1 text-sm font-medium text-[var(--color-primary)]">
            Czytaj regulamin
            <ArrowRight className="size-4 transition-transform group-hover:translate-x-0.5" aria-hidden />
          </span>
        </Link>

        <Link
          to="/polityka-prywatnosci"
          className="group rounded-xl border border-[var(--color-border)] p-5 transition-colors hover:border-[var(--color-primary)]"
        >
          <ShieldCheck className="size-6 text-[var(--color-primary)]" aria-hidden />
          <h2 className="mt-3 font-display text-xl font-semibold tracking-tight">
            Polityka prywatności
          </h2>
          <p className="mt-1 text-sm leading-relaxed text-[var(--color-muted-foreground)]">
            Jakie dane przetwarzamy, w jakim celu i jak długo: klauzula informacyjna RODO,
            Twoje prawa, eksport danych i prawo do zapomnienia. Administrator danych:
            admin@1polska.pl.
          </p>
          <span className="mt-3 inline-flex items-center gap-1 text-sm font-medium text-[var(--color-primary)]">
            Czytaj politykę
            <ArrowRight className="size-4 transition-transform group-hover:translate-x-0.5" aria-hidden />
          </span>
        </Link>
      </div>

      <p className="mt-6 text-sm leading-relaxed text-[var(--color-muted-foreground)]">
        Oba dokumenty akceptujesz jednym polem wyboru przy rejestracji konta; zapisujemy
        wersje dokumentów, które zaakceptowałeś. O istotnych zmianach informujemy e-mailem.
      </p>
    </div>
  );
}
