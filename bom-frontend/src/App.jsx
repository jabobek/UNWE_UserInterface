import { BrowserRouter as Router, Route, Routes } from "react-router-dom";
import { AuthProvider } from "./context/AuthContext";
import PrivateRoute from "./context/PrivateRoute";
import AppHeader from "./components/AppHeader";
import AppFooter from "./components/AppFooter";
import Login from "./components/Login";
import ProductsPage from "./pages/ProductsPage";
import MaterialsPage from "./pages/MaterialsPage";
import ExpensesPage from "./pages/ExpensesPage";
import CalculatorPage from "./pages/CalculatorPage";
import "./App.css";

function App() {
  return (
    <AuthProvider>
      <Router>
        <div className="app-wrapper">
          <AppHeader />

          <main className="app-container">
            <Routes>
              <Route path="/login" element={<Login />} />

              <Route
                path="/"
                element={
                  <PrivateRoute>
                    <ProductsPage />
                  </PrivateRoute>
                }
              />
              <Route
                path="/materials"
                element={
                  <PrivateRoute>
                    <MaterialsPage />
                  </PrivateRoute>
                }
              />
              <Route
                path="/expenses"
                element={
                  <PrivateRoute>
                    <ExpensesPage />
                  </PrivateRoute>
                }
              />
              <Route
                path="/calculator"
                element={
                  <PrivateRoute>
                    <CalculatorPage />
                  </PrivateRoute>
                }
              />

              <Route path="*" element={<h2>404 - Page Not Found</h2>} />
            </Routes>
          </main>

          <AppFooter />
        </div>
      </Router>
    </AuthProvider>
  );
}

export default App;