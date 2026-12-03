import React, { createContext, useCallback, useContext, useEffect, useState } from "react";
import { api, registerAuthHandlers, setApiAccessToken } from "../api/client";

export const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  // Access token is kept exclusively in memory; refresh relies on HttpOnly cookie
  const [accessToken, setAccessToken] = useState(null);
  const [user, setUser] = useState(null);
  const [quota, setQuota] = useState(null);
  const [isInitializing, setIsInitializing] = useState(true);

  const applyAuth = useCallback((authResponse) => {
    setApiAccessToken(authResponse.accessToken);
    setAccessToken(authResponse.accessToken);
    setUser(authResponse.user);
  }, []);

  const clearAuth = useCallback(() => {
    setApiAccessToken(null);
    setAccessToken(null);
    setUser(null);
    setQuota(null);
  }, []);

  const refreshQuota = useCallback(async () => {
    try {
      const data = await api.get("/models/quota");
      setQuota(data);
      return data;
    } catch {
      return null;
    }
  }, []);

  const refreshSession = useCallback(async () => {
    try {
      const response = await api.post("/auth/refresh", {}, { skipAuth: true });
      if (response?.accessToken) {
        applyAuth(response);
        return response.accessToken;
      }
      clearAuth();
      return null;
    } catch {
      clearAuth();
      return null;
    }
  }, [applyAuth, clearAuth]);

  useEffect(() => {
    registerAuthHandlers({
      onRefresh: refreshSession,
      onUnauthorized: clearAuth,
    });
  }, [refreshSession, clearAuth]);

  useEffect(() => {
    let mounted = true;
    (async () => {
      const token = await refreshSession();
      if (mounted && token) {
        await refreshQuota();
      }
      if (mounted) {
        setIsInitializing(false);
      }
    })();
    return () => {
      mounted = false;
    };
  }, [refreshSession, refreshQuota]);

  const login = async (email, password) => {
    try {
      const response = await api.post(
        "/auth/login",
        { email, password },
        { skipAuth: true }
      );
      applyAuth(response);
      await refreshQuota();
      return { success: true };
    } catch (error) {
      return { success: false, message: error.message || "Invalid email or password." };
    }
  };

  const register = async ({ email, password, firstName, lastName }) => {
    try {
      const response = await api.post(
        "/auth/register",
        { email, password, firstName, lastName },
        { skipAuth: true }
      );
      applyAuth(response);
      await refreshQuota();
      return { success: true };
    } catch (error) {
      return { success: false, message: error.message || "Registration failed." };
    }
  };

  const logout = async () => {
    try {
      await api.post("/auth/logout", {}, { skipAuth: true });
    } catch {
      // Ignore network errors during logout cleanup
    } finally {
      clearAuth();
    }
  };

  const isAuthenticated = Boolean(accessToken && user);
  const isAdmin = user?.role === "Administrator";

  return (
    <AuthContext.Provider
      value={{
        user,
        accessToken,
        isAuthenticated,
        isAdmin,
        isInitializing,
        quota,
        refreshQuota,
        login,
        register,
        logout,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  return useContext(AuthContext);
}
