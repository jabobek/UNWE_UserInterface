import React, { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import {
  AppBar,
  Box,
  Chip,
  Drawer,
  IconButton,
  LinearProgress,
  Toolbar,
  Tooltip,
  Typography,
} from "@mui/material";
import MenuIcon from "@mui/icons-material/Menu";
import LightModeIcon from "@mui/icons-material/LightMode";
import DarkModeIcon from "@mui/icons-material/DarkMode";
import LogoutIcon from "@mui/icons-material/Logout";
import StorageIcon from "@mui/icons-material/Storage";
import { useAuth } from "../context/AuthContext";
import { useThemeMode } from "../context/ThemeContext";
import { DesktopNavBar, MobileNavList } from "./NavBar";
import { formatMegabytes } from "../utils/formatters";
import texts from "../locales/texts.json";

function AppHeader() {
  const { isAuthenticated, user, quota, logout } = useAuth();
  const { mode, toggleTheme } = useThemeMode();
  const [drawerOpen, setDrawerOpen] = useState(false);
  const navigate = useNavigate();

  if (!isAuthenticated) {
    return null;
  }

  const usedBytes = quota?.usedBytes ?? user?.usedStorageBytes ?? 0;
  const quotaBytes = quota?.quotaBytes ?? user?.storageQuotaBytes ?? 1073741824;
  const quotaPercent = quotaBytes > 0 ? Math.min(100, Math.round((usedBytes / quotaBytes) * 100)) : 0;

  const handleLogout = async () => {
    await logout();
    navigate("/login");
  };

  return (
    <>
      <AppBar
        position="sticky"
        color="inherit"
        elevation={0}
        sx={{
          borderBottom: 1,
          borderColor: "divider",
          borderLeft: 0,
          borderRight: 0,
          borderTop: 0,
          borderRadius: 0,
          bgcolor: "background.paper",
        }}
      >
        <Toolbar sx={{ gap: 1.5, minHeight: { xs: 56, md: 64 } }}>
          <IconButton
            edge="start"
            color="inherit"
            aria-label="Open navigation menu"
            onClick={() => setDrawerOpen(true)}
            sx={{ display: { lg: "none" } }}
          >
            <MenuIcon />
          </IconButton>

          <Box
            component={Link}
            to="/"
            sx={{
              display: "flex",
              alignItems: "center",
              gap: 0.75,
              textDecoration: "none",
              color: "text.primary",
              mr: 1,
            }}
          >
            <Typography component="span" variant="subtitle1" fontWeight={700} lineHeight={1}>
              {texts.app.logoSymbol}
            </Typography>
            <Typography variant="subtitle1" fontWeight={700} noWrap>
              {texts.app.name}
            </Typography>
          </Box>

          <DesktopNavBar />

          <Box sx={{ flexGrow: 1 }} />

          <Tooltip title={`Storage used: ${formatMegabytes(usedBytes)} / ${formatMegabytes(quotaBytes)}`}>
            <Box
              component={Link}
              to="/my-models"
              sx={{
                display: { xs: "none", sm: "flex" },
                flexDirection: "column",
                minWidth: 130,
                textDecoration: "none",
                color: "text.secondary",
                px: 1.25,
                py: 0.5,
                borderRadius: 0,
                border: 1,
                borderColor: "divider",
              }}
            >
              <Box sx={{ display: "flex", alignItems: "center", justifyContent: "space-between", gap: 0.5 }}>
                <StorageIcon sx={{ fontSize: 13 }} />
                <Typography variant="caption" fontWeight={600} noWrap>
                  {formatMegabytes(usedBytes)} / {formatMegabytes(quotaBytes)}
                </Typography>
              </Box>
              <LinearProgress
                variant="determinate"
                value={quotaPercent}
                color={quotaPercent > 90 ? "error" : quotaPercent > 75 ? "warning" : "primary"}
                sx={{ height: 4, borderRadius: 0, mt: 0.5 }}
              />
            </Box>
          </Tooltip>

          <Tooltip title={mode === "dark" ? "Switch to light mode" : "Switch to dark mode"}>
            <IconButton onClick={toggleTheme} color="inherit" aria-label="Toggle color theme">
              {mode === "dark" ? <LightModeIcon fontSize="small" /> : <DarkModeIcon fontSize="small" />}
            </IconButton>
          </Tooltip>

          <Chip
            size="small"
            label={`${user?.firstName || ""} ${user?.lastName || ""}`.trim() || user?.email}
            color={user?.role === "Administrator" ? "secondary" : "default"}
            variant="outlined"
            sx={{ display: { xs: "none", md: "inline-flex" }, maxWidth: 180 }}
          />

          <Tooltip title="Sign out">
            <IconButton onClick={handleLogout} color="inherit" aria-label="Sign out">
              <LogoutIcon fontSize="small" />
            </IconButton>
          </Tooltip>
        </Toolbar>
      </AppBar>

      <Drawer anchor="left" open={drawerOpen} onClose={() => setDrawerOpen(false)}>
        <Box sx={{ p: 2, display: "flex", alignItems: "center", gap: 1 }}>
          <Typography variant="subtitle1" fontWeight={700}>
            {texts.app.name}
          </Typography>
        </Box>
        <Box sx={{ px: 2, pb: 1.5 }}>
          <Typography variant="caption" color="text.secondary" display="block">
            {user?.email} ({user?.role})
          </Typography>
          <Typography variant="caption" color="text.secondary" display="block" sx={{ mt: 0.5 }}>
            Storage: {formatMegabytes(usedBytes)} / {formatMegabytes(quotaBytes)}
          </Typography>
          <LinearProgress
            variant="determinate"
            value={quotaPercent}
            color={quotaPercent > 90 ? "error" : "primary"}
            sx={{ height: 5, borderRadius: 0, mt: 0.5 }}
          />
        </Box>
        <MobileNavList onNavigate={() => setDrawerOpen(false)} />
      </Drawer>
    </>
  );
}

export default AppHeader;
