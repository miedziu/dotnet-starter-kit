import { Navigate, useParams } from "react-router-dom";

/**
 * Referral entry point. `/r/{username}` is the stable link users share; it just
 * forwards into the registration wizard with the referrer pre-filled.
 */
export function ReferralPage() {
  const { username = "" } = useParams();
  return <Navigate to={`/register?ref=${encodeURIComponent(username)}`} replace />;
}
