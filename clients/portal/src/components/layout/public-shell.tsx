import { Link, NavLink, Outlet } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { Landmark, LogIn, Menu, UserRound } from "lucide-react";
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
      <header className="sticky top-0 z-40 border-b border-[var(--color-border)] bg-[color-mix(in_oklch,var(--color-background)_88%,transparent)] backdrop-blur">
        <div className="mx-auto flex h-16 w-full max-w-6xl items-center gap-6 px-4 md:px-6">
          <Link to="/" className="flex items-center gap-2 font-semibold tracking-tight">
            <span className="grid size-9 place-items-center rounded-lg bg-[var(--color-primary)] text-[var(--color-primary-foreground)]">
              <Landmark className="size-4.5" aria-hidden />
            </span>
            <span className="font-display text-lg">{t("brand")}</span>
          </Link>

          <nav className="hidden items-center gap-1 md:flex" aria-label={t("nav.primary")}>
            <NavItem to="/">{t("nav.home")}</NavItem>
            <NavItem to="/units">{t("nav.units")}</NavItem>
            <NavItem to="/electoral-districts">{t("nav.districts")}</NavItem>
            <NavItem to="/proposals">{t("nav.proposals")}</NavItem>
            <NavItem to="/representatives">{t("nav.candidates")}</NavItem>
          </nav>

          <div className="ml-auto flex items-center gap-2">
            {isAuthenticated ? (
              <Button asChild size="sm" variant="outline">
                <Link to="/app">
                  <UserRound className="size-4" aria-hidden />
                  {t("nav.account")}
                </Link>
              </Button>
            ) : (
              <>
                <Button asChild size="sm" variant="outline">
                  <Link to="/register">{t("nav.register")}</Link>
                </Button>
                <Button asChild size="sm">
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
              <Link to="/representatives">
                <Menu className="size-5" aria-hidden />
              </Link>
            </Button>
          </div>
        </div>
      </header>

      <main className="flex-1">
        <Outlet />
      </main>

      <footer className="border-t border-[var(--color-border)] py-8">
        <div className="mx-auto flex w-full max-w-6xl flex-col gap-2 px-4 text-xs text-[var(--color-muted-foreground)] md:flex-row md:items-center md:justify-between md:px-6">
          <span>{t("footer.rights")}</span>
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
            ? "bg-[var(--color-accent)] text-[var(--color-accent-foreground)]"
            : "text-[var(--color-muted-foreground)] hover:text-[var(--color-foreground)]",
        )
      }
    >
      {children}
    </NavLink>
  );
}
