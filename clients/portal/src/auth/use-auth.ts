import { useContext } from "react";
import { AuthContext } from "@/auth/auth-context-def";

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error("useAuth must be used within AuthProvider");
  }
  return ctx;
}
