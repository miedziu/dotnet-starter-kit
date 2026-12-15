import {
  LayoutDashboard,
  MapPin,
  Megaphone,
  Settings,
  UserRound,
} from "lucide-react";
import type { StringKey } from "@/locales/pl";

export type NavSpec = {
  /** Route path. Public entries intentionally leave the /app shell. */
  to: string;
  /** Klucz z pl.ts (`common.*`) rozwiązywany przy renderowaniu. */
  labelKey: StringKey;
  icon: React.ComponentType<{ className?: string }>;
};

export type NavSection = {
  id: string;
  captionKey: StringKey;
  icon: React.ComponentType<{ className?: string }>;
  items: NavSpec[];
};

// Everything here is reachable by any signed-in user: there is no per-feature
// permission gate in the product yet. When one is added, mirror the permission
// the endpoint enforces - the sidebar must never offer a page the API rejects.
export const topNavTop: NavSpec[] = [
  { to: "/konto", labelKey: "common.nav.app", icon: LayoutDashboard },
];

export const topNavBottom: NavSpec[] = [
  { to: "/ustawienia", labelKey: "common.nav.settings", icon: Settings },
];

export const sections: NavSection[] = [
  {
    id: "browse",
    captionKey: "common.nav.section.browse",
    icon: MapPin,
    items: [
      { to: "/rejony", labelKey: "common.nav.units", icon: MapPin },
      { to: "/okregi-wyborcze", labelKey: "common.nav.districts", icon: MapPin },
      { to: "/postulaty", labelKey: "common.nav.proposals", icon: Megaphone },
      { to: "/kandydaci", labelKey: "common.nav.candidates", icon: UserRound },
    ],
  },
];

export function visibleSections(): NavSection[] {
  return sections;
}

export function visibleItems(items: NavSpec[]): NavSpec[] {
  return items;
}

/** Find the section whose items contain the given path (best prefix match). */
export function findSectionForPath(pathname: string): string | null {
  let bestId: string | null = null;
  let bestLen = 0;
  for (const s of sections) {
    for (const item of s.items) {
      if (pathname.startsWith(item.to) && item.to.length > bestLen) {
        bestLen = item.to.length;
        bestId = s.id;
      }
    }
  }
  return bestId;
}
