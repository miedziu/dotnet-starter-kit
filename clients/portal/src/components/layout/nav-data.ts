import {
  LayoutDashboard,
  MapPin,
  Megaphone,
  Settings,
  UserRound,
} from "lucide-react";
import type { ParseKeys } from "i18next";

export type NavSpec = {
  /** Route path. Public entries intentionally leave the /app shell. */
  to: string;
  /** `common` namespace key resolved at render time (labels localize live). */
  labelKey: ParseKeys<"common">;
  icon: React.ComponentType<{ className?: string }>;
};

export type NavSection = {
  id: string;
  captionKey: ParseKeys<"common">;
  icon: React.ComponentType<{ className?: string }>;
  items: NavSpec[];
};

// Everything here is reachable by any signed-in user: there is no per-feature
// permission gate in the product yet. When one is added, mirror the permission
// the endpoint enforces - the sidebar must never offer a page the API rejects.
export const topNavTop: NavSpec[] = [
  { to: "/app", labelKey: "nav.app", icon: LayoutDashboard },
];

export const topNavBottom: NavSpec[] = [
  { to: "/app/settings", labelKey: "nav.settings", icon: Settings },
];

export const sections: NavSection[] = [
  {
    id: "browse",
    captionKey: "nav.section.browse",
    icon: MapPin,
    items: [
      { to: "/units", labelKey: "nav.units", icon: MapPin },
      { to: "/electoral-districts", labelKey: "nav.districts", icon: MapPin },
      { to: "/proposals", labelKey: "nav.proposals", icon: Megaphone },
      { to: "/representatives", labelKey: "nav.candidates", icon: UserRound },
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
