import React, { useContext } from "react";
import { Navigate } from "react-router-dom";
import { AuthContext } from "./AuthContext";

function PrivateRoute({ children }) {
  const { userEmail } = useContext(AuthContext);
  return userEmail ? children : <Navigate to="/login" replace />;
}

export default PrivateRoute;