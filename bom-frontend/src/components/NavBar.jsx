import React, { useContext } from "react";
import { NavLink, useNavigate } from "react-router-dom";
import { AuthContext } from "../context/AuthContext";

function NavBar() {
  const { userEmail, logout } = useContext(AuthContext);
  const navigate = useNavigate();

  const handleLogout = () => {
    logout();
    navigate("/login");
  };

  if (!userEmail) return null;

  return (
    <nav className="nav-bar">
      <NavLink
        to="/"
        end
        className={({ isActive }) => (isActive ? "nav-item active" : "nav-item")}
      >
        Products
      </NavLink>
      <NavLink
        to="/materials"
        className={({ isActive }) => (isActive ? "nav-item active" : "nav-item")}
      >
        Materials
      </NavLink>
      <NavLink
        to="/expenses"
        className={({ isActive }) => (isActive ? "nav-item active" : "nav-item")}
      >
        Cost Types
      </NavLink>
      <NavLink
        to="/calculator"
        className={({ isActive }) => (isActive ? "nav-item active" : "nav-item")}
      >
        New Specification
      </NavLink>
      <button onClick={handleLogout} className="logout-nav-btn">
        Logout
      </button>
    </nav>
  );
}

export default NavBar;