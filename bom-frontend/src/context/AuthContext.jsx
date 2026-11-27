import React, { createContext, useState, useEffect } from "react";
import { API_URL } from "../config";

export const AuthContext = createContext();

export const AuthProvider = ({ children }) => {
  const [userEmail, setUserEmail] = useState(null);
  const [userName, setUserName] = useState(null);
  const [role, setRole] = useState(null);

  useEffect(() => {
    const savedEmail = localStorage.getItem("userEmail");
    const savedName = localStorage.getItem("userName");
    const savedRole = localStorage.getItem("userRole");
    if (savedEmail) {
      setUserEmail(savedEmail);
      setUserName(savedName);
      setRole(savedRole);
    }
  }, []);

  const login = async (email, password) => {
    try {
      const response = await fetch(`${API_URL}/User/${encodeURIComponent(email)}`);
      if (!response.ok) {
        return { success: false, message: "Invalid email or password" };
      }

      const user = await response.json();

      if (user.UserPassword !== password || user.isActive !== 1) {
        return { success: false, message: "Invalid email or password" };
      }

      const userRole =
        user.UserAccessLevelName === "Administrator" ? "admin" : "user";
      const fullName = `${user.FirstName} ${user.LastName}`;

      setUserEmail(user.email);
      setUserName(fullName);
      setRole(userRole);

      localStorage.setItem("userEmail", user.email);
      localStorage.setItem("userName", fullName);
      localStorage.setItem("userRole", userRole);

      return { success: true };
    } catch (error) {
      console.error("Login error:", error);
      return { success: false, message: "Cannot connect to backend server" };
    }
  };

  const logout = () => {
    setUserEmail(null);
    setUserName(null);
    setRole(null);
    localStorage.removeItem("userEmail");
    localStorage.removeItem("userName");
    localStorage.removeItem("userRole");
  };

  return (
    <AuthContext.Provider value={{ userEmail, userName, role, login, logout }}>
      {children}
    </AuthContext.Provider>
  );
};