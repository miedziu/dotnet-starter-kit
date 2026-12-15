import { Link, NavLink, Outlet } from "react-router-dom";
import { LogIn, Menu, UserRound } from "lucide-react";
import { useAuth } from "@/auth/use-auth";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/cn";
import { StorageConsentBanner } from "@/components/storage-consent-banner";
import { t } from "@/locales/pl";

/**
 * Public shell — the marketing/browse chrome for visitors who are not signed
 * in. Browsing districts and candidates never requires an account; signing in
 * only unlocks voting and the account area.
 */
export function PublicShell() {
  const { isAuthenticated } = useAuth();

  return (
    <div className="flex min-h-screen flex-col bg-[var(--color-background)] text-[var(--color-foreground)]">
      <header className="sticky top-0 z-40 bg-[#044687] text-white shadow-[0_1px_0_rgb(0_0_0/0.15)]">
        <div className="mx-auto flex h-16 w-full max-w-6xl items-center gap-6 px-4 md:px-6">
          <Link to="/" className="flex items-center gap-2 font-semibold tracking-tight">
            <img src="/logo-1polska.png" alt="" aria-hidden className="size-9 object-contain" />
          </Link>

          <nav className="hidden items-center gap-1 md:flex" aria-label={t("civic.nav.primary")}>
            <NavItem to="/">{t("civic.nav.home")}</NavItem>
            <NavItem to="/rejony">{t("civic.nav.units")}</NavItem>
            <NavItem to="/okregi-wyborcze">{t("civic.nav.districts")}</NavItem>
            <NavItem to="/postulaty">{t("civic.nav.proposals")}</NavItem>
            <NavItem to="/kandydaci">{t("civic.nav.candidates")}</NavItem>
          </nav>

          <div className="ml-auto flex items-center gap-2">
            {isAuthenticated ? (
              <Button asChild size="sm" variant="outline" className="border-white/60 text-white hover:bg-white/10">
                <Link to="/konto">
                  <UserRound className="size-4" aria-hidden />
                  {t("civic.nav.account")}
                </Link>
              </Button>
            ) : (
              <>
                <Button asChild size="sm" variant="outline" className="border-white/60 text-white hover:bg-white/10">
                  <Link to="/rejestracja">{t("civic.nav.register")}</Link>
                </Button>
                <Button asChild size="sm" className="bg-white text-[#044687] hover:bg-white/90">
                  <Link to="/login">
                    <LogIn className="size-4" aria-hidden />
                    {t("civic.nav.signIn")}
                  </Link>
                </Button>
              </>
            )}
            <Button
              asChild
              size="icon"
              variant="ghost"
              className="md:hidden"
              aria-label={t("civic.nav.primary")}
            >
              <Link to="/kandydaci">
                <Menu className="size-5" aria-hidden />
              </Link>
            </Button>
          </div>
        </div>
      </header>

      {/* flex-col so full-height pages (AuthShell card, 404) can claim the
          space between header and footer with flex-1 instead of stacking
          their own 100vh. Page roots are single block containers
          (mx-auto max-w-* or full-width), which stretch/center in a flex
          column exactly as they did in block flow. */}
      <main className="flex flex-1 flex-col">
        <Outlet />
      </main>

      <footer className="border-t border-[var(--color-border)] py-8">
        <div className="mx-auto flex w-full max-w-6xl flex-col gap-3 px-4 text-xs text-[var(--color-muted-foreground)] md:flex-row md:items-center md:justify-between md:px-6">
          <span>{t("civic.footer.rights")}</span>
          <nav className="flex flex-wrap items-center gap-x-4 gap-y-1" aria-label="Informacje prawne">
            <Link to="/o-co-chodzi" className="hover:text-[var(--color-foreground)]">O co chodzi?</Link>
            <Link to="/prawne" className="hover:text-[var(--color-foreground)]">Informacje prawne</Link>
          </nav>
          <span>{t("civic.footer.note")}</span>
        </div>
      </footer>
      <StorageConsentBanner />
    </div>
  );
}

function NavItem({ to, children }: { to: string; children: React.ReactNode }) {
  return (
    <NavLink
      to={to}
      end={to === "/"}
      className={({ isActive }) =>
        cn(
          "rounded-md px-3 py-2 text-sm font-medium transition-colors",
          isActive
            ? "bg-[rgb(255_255_255/0.18)] text-white"
            : "text-white/75 hover:text-white",
        )
      }
    >
      {children}
    </NavLink>
  );
}
