import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from "react";
import { setUnauthorizedHandler, tokenStore } from "../api/client";
import { authApi } from "../api/endpoints";
import type { AuthResponse, CurrentUser } from "../api/types";
import type { Permission } from "./permissions";

interface AuthState {
  user: CurrentUser | null;
  loading: boolean;
  signIn: (response: AuthResponse) => void;
  signOut: () => void;
  /** Reloads the signed-in user, e.g. after the profile changed. */
  refresh: () => Promise<void>;
  can: (permission: Permission) => boolean;
}

const AuthContext = createContext<AuthState | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<CurrentUser | null>(null);
  const [loading, setLoading] = useState(() => tokenStore.get() !== null);

  const signOut = useCallback(() => {
    tokenStore.clear();
    setUser(null);
  }, []);

  const signIn = useCallback((response: AuthResponse) => {
    tokenStore.set(response.accessToken);
    setUser(response.user);
  }, []);

  const refresh = useCallback(async () => setUser(await authApi.me()), []);

  useEffect(() => {
    setUnauthorizedHandler(signOut);
    if (!tokenStore.get()) return;
    // The token may have expired or the account may have been deactivated: ask the API who we are.
    authApi.me().then(setUser).catch(signOut).finally(() => setLoading(false));
  }, [signOut]);

  // Role permissions can change while the app is open (an admin edits a role):
  // re-read them whenever the user comes back to the tab, so the menu follows.
  useEffect(() => {
    const onVisible = () => {
      if (document.visibilityState === "visible" && tokenStore.get()) authApi.me().then(setUser).catch(() => {});
    };
    document.addEventListener("visibilitychange", onVisible);
    return () => document.removeEventListener("visibilitychange", onVisible);
  }, []);

  const value = useMemo<AuthState>(
    () => ({ user, loading, signIn, signOut, refresh, can: (p) => user?.permissions.includes(p) ?? false }),
    [user, loading, signIn, signOut, refresh],
  );
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const context = useContext(AuthContext);
  if (!context) throw new Error("useAuth must be used inside AuthProvider");
  return context;
}
