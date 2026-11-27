import React, { useState, useContext } from "react";
import { useNavigate } from "react-router-dom";
import { FaRegEnvelope, FaLock } from "react-icons/fa";
import { AuthContext } from "../context/AuthContext";
import "../style/Login.css";

function Login() {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState("");
  const { login } = useContext(AuthContext);
  const navigate = useNavigate();

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError("");
    const result = await login(email, password);
    if (result.success) {
      navigate("/");
    } else {
      setError(result.message);
    }
  };

  return (
    <div className="login-page-wrapper">
      <div className="login-card">
        <h2 className="login-title">LOGIN</h2>
        <form onSubmit={handleSubmit}>
          <div className="input-icon-group">
            <input
              type="email"
              placeholder="Email"
              value={email}
              required
              onChange={(e) => setEmail(e.target.value)}
            />
            <FaRegEnvelope className="input-right-icon" />
          </div>

          <div className="input-icon-group">
            <input
              type="password"
              placeholder="Password"
              value={password}
              required
              onChange={(e) => setPassword(e.target.value)}
            />
            <FaLock className="input-right-icon" />
          </div>

          <button type="submit" className="login-submit-btn">
            Login
          </button>
        </form>
        {error && <p className="login-error">{error}</p>}
      </div>
    </div>
  );
}

export default Login;