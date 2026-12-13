import { useEffect } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { addReferralUsername } from "@/hooks/use-referral";

/**
 * Referral entry point. `/r/{username}` is the stable link users share; the
 * username is accumulated in this browser's stored referrer user list (kept across
 * visits and registrations) and the visitor is forwarded to registration.
 */
export function ReferralPage() {
  const { username = "" } = useParams();
  const navigate = useNavigate();

  useEffect(() => {
    addReferralUsername(username);
    navigate("/rejestracja", { replace: true });
  }, [username, navigate]);

  return null;
}
