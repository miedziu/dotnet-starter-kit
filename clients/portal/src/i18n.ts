import i18n from "i18next";
import LanguageDetector from "i18next-browser-languagedetector";
import { initReactI18next } from "react-i18next";
import { fallbackChain, missingKeyFallback } from "@/lib/i18n-fallback";
import plCommon from "@/locales/pl-PL/common.json";
import plAuth from "@/locales/pl-PL/auth.json";
import plCivic from "@/locales/pl-PL/civic.json";

// The portal ships Polish-only (ADR-0005): one locale, Polish URLs and strings.
// en-US/pt-BR catalog files remain in the repo but are not registered.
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

// pl-PL catalogs ship in the main bundle and its route catalogs load with their routes.
// There is no second language to lazy-load.
const LAZY_LANGUAGES: Partial<
  Record<(typeof SUPPORTED)[number], () => Promise<{ default: Record<string, Catalog> }>>
> = {};
const loadedLanguages = new Set<string>(["pl-PL"]);

async function loadLanguage(lng: string) {
  const load = LAZY_LANGUAGES[lng as (typeof SUPPORTED)[number]];
  if (!load || loadedLanguages.has(lng)) return;
  const { default: bundle } = await load();
  for (const ns of NAMESPACES) {
    const catalog = bundle[ns];
    if (catalog) i18n.addResourceBundle(lng, ns, catalog, true, true);
  }
  loadedLanguages.add(lng);
}

let latestSwitch = 0;

// Every language switch goes through here so the catalog lands before the UI re-renders in it:
// react-i18next re-renders on languageChanged, not when a bundle is added. When the chunk fails
// to load this rejects before i18next sees the new language, so neither the UI nor the
// detector's persisted choice moves. Resolves false when a later switch landed while this
// catalog was loading: applying it now would undo the newer choice, and reporting its failure
// would contradict the language the user now sees.
export async function changeLanguage(lng: string): Promise<boolean> {
  const thisSwitch = ++latestSwitch;
  try {
    await loadLanguage(lng);
  } catch (error) {
    if (thisSwitch !== latestSwitch) return false;
    throw error;
  }
  if (thisSwitch !== latestSwitch) return false;
  await i18n.changeLanguage(lng);
  return true;
}

// Polish-only: every detected or persisted tag resolves to pl-PL, so a browser
// configured for another language still gets the Polish site (ADR-0005).
const toCanonical = (_lng: string) => "pl-PL";

// Keep the document's language attribute in step with the active locale. index.html ships a
// static lang="en"; without this, a Portuguese UI still declares itself English to screen
// readers, browser translation and hyphenation. Registered once, before init, so it also fires
// for the initial language. It reads resolvedLanguage, the language the text is actually in:
// when a catalog failed to load, `lng` is still the requested one while the UI shows English.
if (typeof document !== "undefined") {
  i18n.on("languageChanged", (lng) => {
    document.documentElement.lang = i18n.resolvedLanguage ?? lng;
  });
}

// Called from main.tsx AFTER loadRuntimeConfig(), so fallbackLng reads the per-deployment
// default: the browser/persisted locale wins, the deployment default is only the fallback.
export async function initI18n(deploymentDefault: string) {
  await i18n
    .use(LanguageDetector)
    .use(initReactI18next)
    .init({
      // Route catalogs are added later through loadNamespaces().
      resources: { "pl-PL": eagerCatalogs },
      fallbackLng: fallbackChain(deploymentDefault, SUPPORTED),
      supportedLngs: [...SUPPORTED],
      ns: NAMESPACES,
      defaultNS: "common",
      interpolation: { escapeValue: false },
      // A key the catalog has not caught up with must not render as itself ("status.invoiced") or
      // swallow the caller's English fallback. Both rules live in missingKeyFallback, which the
      // suite exercises directly; this only adds the development warning.
      parseMissingKeyHandler: (key: string, defaultValue?: string | null) => {
        if (import.meta.env.DEV) {
          console.warn(`[i18n] missing key: ${key}`);
        }
        return missingKeyFallback(key, defaultValue);
      },
      detection: {
        // NO cookie — localStorage only, under this app's own key. The detector's default is the
        // bare "i18nextLng", which both apps would claim on a shared origin and which collides with
        // any other i18next app deployed beside them; every other persisted value here is already
        // namespaced the same way (fsh.<app>.*).
        order: ["querystring", "localStorage", "navigator"],
        caches: ["localStorage"],
        lookupLocalStorage: "fsh.portal.lng",
        lookupQuerystring: "culture",
        convertDetectedLanguage: toCanonical, // every tag -> pl-PL (Polish-only)
      },
    });

  // The detected (or deployment-default) language may be a lazy one: fetch it before the first
  // render so a pt-BR user never sees English first. If the chunk fails, the app still boots and
  // renders English through the fallback chain. i18next has already set (and the detector saved)
  // `language` to the requested tag; switching to en-US here would overwrite that saved choice,
  // so code that needs the language on screen reads resolvedLanguage, which stays en-US.
  try {
    await changeLanguage(i18n.language);
  } catch (error) {
    console.warn(`[i18n] could not load the ${i18n.language} catalog; showing English.`, error);
  }
}

export default i18n;
