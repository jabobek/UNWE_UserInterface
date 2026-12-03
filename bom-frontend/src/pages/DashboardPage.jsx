import React, { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import {
  Alert,
  Box,
  Button,
  Chip,
  CircularProgress,
  Grid,
  LinearProgress,
  List,
  ListItem,
  ListItemButton,
  ListItemText,
  Paper,
  Stack,
  Typography,
} from "@mui/material";
import CloudUploadIcon from "@mui/icons-material/CloudUpload";
import ViewInArIcon from "@mui/icons-material/ViewInAr";
import FolderSpecialIcon from "@mui/icons-material/FolderSpecial";
import CategoryIcon from "@mui/icons-material/Category";
import { api } from "../api/client";
import { useAuth } from "../context/AuthContext";
import { formatBytes, formatCurrency, formatDateShort } from "../utils/formatters";
import texts from "../locales/texts.json";

function DashboardPage() {
  const { user, quota, refreshQuota } = useAuth();
  const [myModels, setMyModels] = useState([]);
  const [materials, setMaterials] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    let active = true;
    async function loadDashboard() {
      setLoading(true);
      setError("");
      try {
        const [modelsData, materialsData] = await Promise.all([
          api.get("/models/my"),
          api.get("/catalog/materials"),
          refreshQuota(),
        ]);
        if (!active) return;
        setMyModels(Array.isArray(modelsData) ? modelsData : []);
        setMaterials(Array.isArray(materialsData) ? materialsData : []);
      } catch (err) {
        if (active) setError(err.message || "Failed to load dashboard data.");
      } finally {
        if (active) setLoading(false);
      }
    }
    loadDashboard();
    return () => {
      active = false;
    };
  }, [refreshQuota]);

  const usedBytes = quota?.usedBytes ?? user?.usedStorageBytes ?? 0;
  const quotaBytes = quota?.quotaBytes ?? user?.storageQuotaBytes ?? 1073741824;
  const quotaPercent = quotaBytes > 0 ? Math.min(100, Math.round((usedBytes / quotaBytes) * 100)) : 0;
  const ownedCount = quota?.ownedModelCount ?? myModels.filter((m) => m.isOwner).length;
  const recentModels = myModels.slice(0, 6);
  const topMaterials = materials.slice(0, 8);

  return (
    <Box>
      <Stack
        direction={{ xs: "column", sm: "row" }}
        justifyContent="space-between"
        alignItems={{ xs: "flex-start", sm: "center" }}
        spacing={2}
        sx={{ mb: 3 }}
      >
        <Box>
          <Typography variant="h4">{texts.dashboard.title}</Typography>
        </Box>
        <Stack direction="row" spacing={1} flexWrap="wrap" useFlexGap>
          <Button component={Link} to="/models/upload" variant="contained" startIcon={<CloudUploadIcon />}>
            {texts.dashboard.uploadModel}
          </Button>
          <Button component={Link} to="/models/library" variant="outlined" startIcon={<ViewInArIcon />}>
            {texts.dashboard.modelLibrary}
          </Button>
          <Button component={Link} to="/materials" variant="outlined" startIcon={<CategoryIcon />}>
            {texts.dashboard.materials}
          </Button>
        </Stack>
      </Stack>

      {error && (
        <Alert severity="error" sx={{ mb: 3 }}>
          {error}
        </Alert>
      )}

      {loading ? (
        <Box sx={{ display: "flex", justifyContent: "center", py: 6 }}>
          <CircularProgress />
        </Box>
      ) : (
        <Grid container spacing={2.5}>
          <Grid item xs={12} md={4}>
            <Paper sx={{ p: 2.5, height: "100%" }}>
              <Typography variant="subtitle2" color="text.secondary">
                Storage Quota
              </Typography>
              <Typography variant="h5" sx={{ mt: 1 }}>
                {formatBytes(usedBytes)} / {formatBytes(quotaBytes)}
              </Typography>
              <LinearProgress
                variant="determinate"
                value={quotaPercent}
                color={quotaPercent > 90 ? "error" : quotaPercent > 75 ? "warning" : "primary"}
                sx={{ height: 8, borderRadius: 0, my: 1.5 }}
              />
              <Typography variant="caption" color="text.secondary">
                {quotaPercent}% used ({formatBytes(Math.max(0, quotaBytes - usedBytes))} remaining)
              </Typography>
            </Paper>
          </Grid>

          <Grid item xs={12} sm={6} md={4}>
            <Paper sx={{ p: 2.5, height: "100%" }}>
              <Stack direction="row" justifyContent="space-between" alignItems="center">
                <Typography variant="subtitle2" color="text.secondary">
                  3D Models
                </Typography>
                <FolderSpecialIcon color="primary" fontSize="small" />
              </Stack>
              <Typography variant="h4" sx={{ mt: 1 }}>
                {myModels.length}
              </Typography>
              <Typography variant="body2" color="text.secondary" sx={{ mt: 0.5 }}>
                {ownedCount} owned by you, {Math.max(0, myModels.length - ownedCount)} saved from library
              </Typography>
            </Paper>
          </Grid>

          <Grid item xs={12} sm={6} md={4}>
            <Paper sx={{ p: 2.5, height: "100%" }}>
              <Stack direction="row" justifyContent="space-between" alignItems="center">
                <Typography variant="subtitle2" color="text.secondary">
                  Available Materials
                </Typography>
                <CategoryIcon color="secondary" fontSize="small" />
              </Stack>
              <Typography variant="h4" sx={{ mt: 1 }}>
                {materials.length}
              </Typography>
              <Typography variant="body2" color="text.secondary" sx={{ mt: 0.5 }}>
                Ready for instant 3D price comparison
              </Typography>
            </Paper>
          </Grid>

          <Grid item xs={12} md={6}>
            <Paper sx={{ p: 2.5 }}>
              <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ mb: 1.5 }}>
                <Typography variant="h6">Recent 3D Models</Typography>
                <Button component={Link} to="/my-models" size="small">
                  View All
                </Button>
              </Stack>
              {recentModels.length === 0 ? (
                <Typography variant="body2" color="text.secondary">
                  No models yet. Click "Upload 3D Model" to get instant material price estimates.
                </Typography>
              ) : (
                <List dense disablePadding>
                  {recentModels.map((model) => (
                    <ListItem key={model.modelId} disablePadding divider>
                      <ListItemButton component={Link} to={`/models/${model.modelId}`}>
                        <ListItemText
                          primary={model.name}
                          secondary={`${Number(model.volumeCm3).toFixed(2)} cm3 | ${formatDateShort(model.createdAt)}`}
                        />
                        <Chip size="small" label={model.fileFormat} variant="outlined" />
                      </ListItemButton>
                    </ListItem>
                  ))}
                </List>
              )}
            </Paper>
          </Grid>

          <Grid item xs={12} md={6}>
            <Paper sx={{ p: 2.5 }}>
              <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ mb: 1.5 }}>
                <Typography variant="h6">Materials Catalog</Typography>
                <Button component={Link} to="/materials" size="small">
                  Manage
                </Button>
              </Stack>
              {topMaterials.length === 0 ? (
                <Typography variant="body2" color="text.secondary">
                  No materials configured yet.
                </Typography>
              ) : (
                <List dense disablePadding>
                  {topMaterials.map((mat) => (
                    <ListItem key={mat.materialId} disablePadding divider>
                      <ListItemButton component={Link} to="/materials">
                        <ListItemText
                          primary={mat.materialName}
                          secondary={`Density: ${mat.materialDensity ?? "-"} g/cm3`}
                        />
                        <Chip
                          size="small"
                          label={`${formatCurrency(mat.latestPrice)} / ${mat.materialMeasure || "unit"}`}
                          variant="outlined"
                        />
                      </ListItemButton>
                    </ListItem>
                  ))}
                </List>
              )}
            </Paper>
          </Grid>
        </Grid>
      )}
    </Box>
  );
}

export default DashboardPage;
