import React from "react";
import { BrowserRouter as Router, Route, Routes } from "react-router-dom";
import { Box, Container, Typography } from "@mui/material";
import { ThemeModeProvider } from "./context/ThemeContext";
import { AuthProvider } from "./context/AuthContext";
import PrivateRoute from "./context/PrivateRoute";
import AppHeader from "./components/AppHeader";
import LoginPage from "./pages/LoginPage";
import DashboardPage from "./pages/DashboardPage";
import ModelLibraryPage from "./pages/ModelLibraryPage";
import MyModelsPage from "./pages/MyModelsPage";
import UploadModelPage from "./pages/UploadModelPage";
import ModelDetailPage from "./pages/ModelDetailPage";
import MaterialsPage from "./pages/MaterialsPage";
import UsersPage from "./pages/UsersPage";

function App() {
  return (
    <ThemeModeProvider>
      <AuthProvider>
        <Router>
          <Box sx={{ display: "flex", flexDirection: "column", minHeight: "100vh" }}>
            <AppHeader />

            <Container maxWidth="xl" component="main" sx={{ flexGrow: 1, py: { xs: 2.5, md: 3.5 } }}>
              <Routes>
                <Route path="/login" element={<LoginPage />} />

                <Route
                  path="/"
                  element={
                    <PrivateRoute>
                      <DashboardPage />
                    </PrivateRoute>
                  }
                />
                <Route
                  path="/models/library"
                  element={
                    <PrivateRoute>
                      <ModelLibraryPage />
                    </PrivateRoute>
                  }
                />
                <Route
                  path="/my-models"
                  element={
                    <PrivateRoute>
                      <MyModelsPage />
                    </PrivateRoute>
                  }
                />
                <Route
                  path="/models/upload"
                  element={
                    <PrivateRoute>
                      <UploadModelPage />
                    </PrivateRoute>
                  }
                />
                <Route
                  path="/models/:id"
                  element={
                    <PrivateRoute>
                      <ModelDetailPage />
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
                  path="/users"
                  element={
                    <PrivateRoute requireAdmin>
                      <UsersPage />
                    </PrivateRoute>
                  }
                />

                <Route
                  path="*"
                  element={
                    <Box sx={{ textAlign: "center", py: 8 }}>
                      <Typography variant="h4">404 - Page Not Found</Typography>
                    </Box>
                  }
                />
              </Routes>
            </Container>
          </Box>
        </Router>
      </AuthProvider>
    </ThemeModeProvider>
  );
}

export default App;
