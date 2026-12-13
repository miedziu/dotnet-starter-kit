import i18n from "i18next";
import { initReactI18next } from "react-i18next";
import { missingKeyFallback } from "@/lib/i18n-fallback";
import plCommon from "@/locales/pl-PL/common.json";
import plAuth from "@/locales/pl-PL/auth.json";
import plCivic from "@/locales/pl-PL/civic.json";

// The portal ships Polish-only (ADR-0005): one locale, Polish URLs and strings.
// There are no other language catalogs in the repo.
export const SUPPORTED = ["pl-PL"] as const;

type Catalog = Record<string, string>;

// Polish catalogs the app shell renders with (layout, sign-in, banners, notification bell). They
// ship in the main bundle so the first paint never waits on a catalog.
const eagerCatalogs = {
  common: plCommon,
  auth: plAuth,
  civic: plCivic,
} satisfies Record<string, Catalog>;

// Polish catalogs only route pages use. Each is its own small chunk, loaded by loadNamespaces()
// in parallel with the page's chunk (see `lazyNamed` in src/routes.tsx), so the page never
// renders before its text is there.
//
// To add a namespace: add its pl-PL JSON here (or to eagerCatalogs when the shell uses it) and
// list it on the routes that use it. `resources`, the namespace list and the t() key types all
// derive from these two maps.
const lazyCatalogs = {
  settings: () => import("@/locales/pl-PL/settings.json"),
  files: () => import("@/locales/pl-PL/files.json"),
} satisfies Record<string, () => Promise<{ default: Catalog }>>;

export type LazyNamespace = keyof typeof lazyCatalogs;

// What src/i18next.d.ts checks every t() key against: the eager and lazy catalogs together.
export type Catalogs = typeof eagerCatalogs & {
  [K in LazyNamespace]: Awaited<ReturnType<(typeof lazyCatalogs)[K]>>["default"];
};

export const NAMESPACES = [...Object.keys(eagerCatalogs), ...Object.keys(lazyCatalogs)];

const pendingNamespaces = new Map<LazyNamespace, Promise<void>>();

// Loads route namespaces into pl-PL. A failed load is forgotten so the
// next navigation retries it.
export function loadNamespaces(namespaces: readonly LazyNamespace[]): Promise<void> {
  return Promise.all(
    namespaces.map((ns) => {
      let pending = pendingNamespaces.get(ns);
      if (!pending) {
        pending = lazyCatalogs[ns]().then(
          ({ default: catalog }) => {
            i18n.addResourceBundle("pl-PL", ns, catalog, true, true);
          },
          (error: unknown) => {
            pendingNamespaces.delete(ns);
            throw error;
          },
        );
        pendingNamespaces.set(ns, pending);
      }
      return pending;
    }),
  ).then(() => undefined);
}

// Keep the document's language attribute in step with the active locale (index.html
// ships lang="pl"; this also fires for the initial language).
if (typeof document !== "undefined") {
  i18n.on("languageChanged", (lng) => {
    document.documentElement.lang = i18n.resolvedLanguage ?? lng;
  });
}

// Polish-only (ADR-0005): one fixed locale — no detection, no persisted
// language choice, nothing to switch. A browser configured for another
// language still gets the Polish site.
export async function initI18n() {
  await i18n
    .use(initReactI18next)
    .init({
      // Route catalogs are added later through loadNamespaces().
      resources: { "pl-PL": eagerCatalogs },
      lng: "pl-PL",
      fallbackLng: "pl-PL",
      supportedLngs: [...SUPPORTED],
      ns: NAMESPACES,
      defaultNS: "common",
      interpolation: { escapeValue: false },
      // A key the catalog has not caught up with must not render as itself ("status.invoiced") or
      // swallow the caller's fallback. Both rules live in missingKeyFallback, which the
      // suite exercises directly; this only adds the development warning.
      parseMissingKeyHandler: (key: string, defaultValue?: string | null) => {
        if (import.meta.env.DEV) {
          console.warn(`[i18n] missing key: ${key}`);
        }
        return missingKeyFallback(key, defaultValue);
      },
    });

  // Drop the language keys older builds persisted: with one language there is
  // nothing to remember, and a stale value must not linger in storage.
  try {
    localStorage.removeItem("fsh.portal.lng");
    localStorage.removeItem("i18nextLng");
  } catch {
    // Storage unavailable (private mode): nothing was persisted either way.
  }
}

export default i18n;
