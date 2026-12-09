const REFERRAL_KEY = "fsh.portal.referralUsernames";
const PENDING_HIGHLIGHT_KEY = "fsh.portal.pendingReferralHighlight";
const MAX_REFERRAL_COUNT = 10;

// Usernames of referrer users captured from /r/{username} visits in this browser.
// The list is deliberately never cleared after registration: a later account
// registered in the same browser submits the same referrer users again, which
// leaves an identical referrer user set behind as a duplicate-account signal.
export function getReferralUsernames(): string[] {
  try {
    const stored = localStorage.getItem(REFERRAL_KEY);
    if (!stored) return [];
    const usernames = JSON.parse(stored) as unknown;
    return Array.isArray(usernames)
      ? usernames.filter((name): name is string => typeof name === "string")
      : [];
  } catch {
    return [];
  }
}

export function addReferralUsername(username: string): void {
  if (!username) return;

  const existing = getReferralUsernames();
  if (existing.includes(username)) return;

  const updated = [...existing, username];
  const trimmed =
    updated.length > MAX_REFERRAL_COUNT
      ? updated.slice(updated.length - MAX_REFERRAL_COUNT)
      : updated;

  try {
    localStorage.setItem(REFERRAL_KEY, JSON.stringify(trimmed));
  } catch {
    // Storage unavailable (private mode, quota) — capture is best-effort.
  }
}

// Pending post-registration highlight, counted down once per profile mount.
export function setPendingReferralHighlight(hasUsernames: boolean): void {
  try {
    if (hasUsernames) {
      localStorage.setItem(PENDING_HIGHLIGHT_KEY, "5");
    } else {
      localStorage.removeItem(PENDING_HIGHLIGHT_KEY);
    }
  } catch {
    // Storage unavailable — the highlight is best-effort.
  }
}

export function checkReferralHighlight(): boolean {
  try {
    const count = Number.parseInt(localStorage.getItem(PENDING_HIGHLIGHT_KEY) ?? "0", 10);
    return Number.isFinite(count) && count > 0;
  } catch {
    return false;
  }
}

export function decrementReferralHighlight(): void {
  try {
    const currentCount = Number.parseInt(localStorage.getItem(PENDING_HIGHLIGHT_KEY) ?? "0", 10);
    const next = Number.isFinite(currentCount) ? Math.max(0, currentCount - 1) : 0;
    localStorage.setItem(PENDING_HIGHLIGHT_KEY, String(next));
  } catch {
    // Storage unavailable — the highlight is best-effort.
  }
}
