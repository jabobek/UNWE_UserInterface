import React from "react";
import { NavLink } from "react-router-dom";
import {
  Box,
  Button,
  Divider,
  List,
  ListItemButton,
  ListItemIcon,
  ListItemText,
} from "@mui/material";
import DashboardIcon from "@mui/icons-material/Dashboard";
import ViewInArIcon from "@mui/icons-material/ViewInAr";
import FolderSpecialIcon from "@mui/icons-material/FolderSpecial";
import CloudUploadIcon from "@mui/icons-material/CloudUpload";
import CategoryIcon from "@mui/icons-material/Category";
import PeopleIcon from "@mui/icons-material/People";
import { useAuth } from "../context/AuthContext";
import texts from "../locales/texts.json";

const BASE_NAV_ITEMS = [
  { label: texts.nav.dashboard, to: "/", icon: <DashboardIcon fontSize="small" />, end: true },
  { label: texts.nav.upload, to: "/models/upload", icon: <CloudUploadIcon fontSize="small" /> },
  { label: texts.nav.myModels, to: "/my-models", icon: <FolderSpecialIcon fontSize="small" /> },
  { label: texts.nav.library, to: "/models/library", icon: <ViewInArIcon fontSize="small" /> },
  { label: texts.nav.materials, to: "/materials", icon: <CategoryIcon fontSize="small" /> },
];

export function useNavItems() {
  const { isAdmin } = useAuth();
  if (!isAdmin) return BASE_NAV_ITEMS;
  return [
    ...BASE_NAV_ITEMS,
    { label: texts.nav.users, to: "/users", icon: <PeopleIcon fontSize="small" /> },
  ];
}

export function DesktopNavBar() {
  const items = useNavItems();

  return (
    <Box sx={{ display: { xs: "none", lg: "flex" }, alignItems: "center", gap: 0.5 }}>
      {items.map((item) => (
        <Button
          key={item.to}
          component={NavLink}
          to={item.to}
          end={item.end}
          size="small"
          startIcon={item.icon}
          sx={{
            color: "text.secondary",
            px: 1.25,
            py: 0.75,
            whiteSpace: "nowrap",
            "&.active": {
              color: "primary.main",
              bgcolor: "action.selected",
            },
          }}
        >
          {item.label}
        </Button>
      ))}
    </Box>
  );
}

export function MobileNavList({ onNavigate }) {
  const items = useNavItems();

  return (
    <List sx={{ width: 260, pt: 1 }}>
      {items.map((item) => (
        <ListItemButton
          key={item.to}
          component={NavLink}
          to={item.to}
          end={item.end}
          onClick={onNavigate}
          sx={{
            mx: 1,
            borderRadius: 0,
            mb: 0.5,
            "&.active": {
              bgcolor: "action.selected",
              color: "primary.main",
              "& .MuiListItemIcon-root": { color: "primary.main" },
            },
          }}
        >
          <ListItemIcon sx={{ minWidth: 36 }}>{item.icon}</ListItemIcon>
          <ListItemText primary={item.label} primaryTypographyProps={{ fontSize: 14, fontWeight: 500 }} />
        </ListItemButton>
      ))}
      <Divider sx={{ my: 1 }} />
    </List>
  );
}
