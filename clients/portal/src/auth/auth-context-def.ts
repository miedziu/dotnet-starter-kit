import { createContext } from "react";

export type AuthUser = {
  id: string;
  email?: string;
  name?: string;
  tenant?: string;
  permissions: string[];
};

export type ImpersonationInfo = {
  /** The original operator's user id, taken from the act_sub claim. */
  actorUserId: string;
  /** The original operator's tenant, taken from the act_tenant claim. */
  actorTenant?: string;
  /** Display name for the original operator if the token carries act_name. */
  actorName?: string;
};

export type AuthContextValue = {
  user: AuthUser | null;
  isAuthenticated: boolean;
  /**
   * True while the provider resolves a stored session at boot — the access
   * token was missing/expired but a refresh token was present, so a silent
   * refresh is in flight. Routes render a loader (not the page, not a redirect)
   * while this is true, so a stale token never flashes a doomed dashboard.
   */
  isInitializing: boolean;
  /**
   * True once permissions have been fetched at least once for the current
   * subject (or no user is signed in). Lets gated UI avoid flashing while the
   * permissions request is still in flight.
   */
  permissionsHydrated: boolean;
  /** Truthy iff the current access token carries act_sub (impersonation mode). */
  impersonation: ImpersonationInfo | null;
  login: (input: { email: string; password: string; tenant: string; twoFactorCode?: string }) => Promise<void>;
  logout: () => void;
  /** Re-fetch the permission set for the signed-in user (e.g. after a role change). */
  refreshPermissions: () => Promise<void>;
  /** Begin impersonating another user. Resolves once the new token is installed. */
  beginImpersonation: (input: {
    targetUserId: string;
    targetTenantId: string;
    reason?: string;
  }) => Promise<void>;
  /**
   * Stop impersonating. Restores the operator's dashboard session for an
   * intra-app impersonation, or signs out (→ /login) when there is no dashboard
   * session to return to — e.g. a root operator who handed off from the admin
   * app, since a SuperAdmin must never hold a tenant-dashboard session.
   * Resolves with `{ signedOut }` so the caller can route accordingly.
   */
  stopImpersonation: () => Promise<{ signedOut: boolean }>;
};

export const AuthContext = createContext<AuthContextValue | null>(null);
