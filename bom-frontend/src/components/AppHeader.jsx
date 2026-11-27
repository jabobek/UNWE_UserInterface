import React, { useContext } from "react";
import { Link } from "react-router-dom";
import { FaIndustry } from "react-icons/fa";
import { AuthContext } from "../context/AuthContext";
import NavBar from "./NavBar";
import "../style/AppHeader.css";

function AppHeader() {
  const { userEmail } = useContext(AuthContext);

  if (!userEmail) return null;

  return (
    <header className="app-header">
      <Link to="/" className="header-brand">
        <div className="brand-logo-box">
          <FaIndustry size={15} />
        </div>
        <span>BOM Costing System</span>
      </Link>
      <NavBar />
    </header>
  );
}

export default AppHeader;