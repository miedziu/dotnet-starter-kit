import { Link, NavLink, Outlet } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { LogIn, Menu, UserRound } from "lucide-react";
import { useAuth } from "@/auth/use-auth";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/cn";

/**
 * Public shell — the marketing/browse chrome for visitors who are not signed
 * in. Browsing districts and candidates never requires an account; signing in
 * only unlocks voting and the account area.
 */
export function PublicShell() {
  const { t } = useTranslation("civic");
  const { isAuthenticated } = useAuth();

  return (
    <div className="flex min-h-screen flex-col bg-[var(--color-background)] text-[var(--color-foreground)]">
      <header className="sticky top-0 z-40 bg-[#044687] text-white shadow-[0_1px_0_rgb(0_0_0/0.15)]">
        <div className="mx-auto flex h-16 w-full max-w-6xl items-center gap-6 px-4 md:px-6">
          <Link to="/" className="flex items-center gap-2 font-semibold tracking-tight">
            <img src="/logo-1polska.png" alt="" aria-hidden className="size-9 object-contain" />
            <span className="font-display text-lg [&::first-letter]:[text-shadow:2px_0_0_#e12b31]">{t("brand")}</span>
          </Link>

          <nav className="hidden items-center gap-1 md:flex" aria-label={t("nav.primary")}>
            <NavItem to="/">{t("nav.home")}</NavItem>
            <NavItem to="/units">{t("nav.units")}</NavItem>
            <NavItem to="/electoral-districts">{t("nav.districts")}</NavItem>
            <NavItem to="/proposals">{t("nav.proposals")}</NavItem>
            <NavItem to="/candidates">{t("nav.candidates")}</NavItem>
          </nav>

          <div className="ml-auto flex items-center gap-2">
            {isAuthenticated ? (
              <Button asChild size="sm" variant="outline" className="border-white/60 text-white hover:bg-white/10">
                <Link to="/app">
                  <UserRound className="size-4" aria-hidden />
                  {t("nav.account")}
                </Link>
              </Button>
            ) : (
              <>
                <Button asChild size="sm" variant="outline" className="border-white/60 text-white hover:bg-white/10">
                  <Link to="/register">{t("nav.register")}</Link>
                </Button>
                <Button asChild size="sm" className="bg-white text-[#044687] hover:bg-white/90">
                  <Link to="/login">
                    <LogIn className="size-4" aria-hidden />
                    {t("nav.signIn")}
                  </Link>
                </Button>
              </>
            )}
            <Button
              asChild
              size="icon"
              variant="ghost"
              className="md:hidden"
              aria-label={t("nav.primary")}
            >
              <Link to="/candidates">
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
          <span>{t("footer.rights")}</span>
          <nav className="flex flex-wrap items-center gap-x-4 gap-y-1" aria-label="Informacje prawne">
            <Link to="/about" className="hover:text-[var(--color-foreground)]">O co chodzi?</Link>
            <Link to="/privacy-policy" className="hover:text-[var(--color-foreground)]">Polityka prywatności</Link>
            <Link to="/terms" className="hover:text-[var(--color-foreground)]">Regulamin</Link>
          </nav>
          <span>{t("footer.note")}</span>
        </div>
      </footer>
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
