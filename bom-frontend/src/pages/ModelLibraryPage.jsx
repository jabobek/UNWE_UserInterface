import React, { useCallback, useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import {
  Alert,
  Box,
  Button,
  Card,
  CardActions,
  CardContent,
  Chip,
  CircularProgress,
  FormControl,
  Grid,
  InputLabel,
  MenuItem,
  Paper,
  Select,
  Stack,
  TextField,
  Typography,
} from "@mui/material";
import SearchIcon from "@mui/icons-material/Search";
import PlaylistAddIcon from "@mui/icons-material/PlaylistAdd";
import PlaylistRemoveIcon from "@mui/icons-material/PlaylistRemove";
import VisibilityIcon from "@mui/icons-material/Visibility";
import { api } from "../api/client";
import { formatBytes } from "../utils/formatters";
import texts from "../locales/texts.json";

function ModelLibraryPage() {
  const [models, setModels] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [search, setSearch] = useState("");
  const [formatFilter, setFormatFilter] = useState("");
  const [categoryFilter, setCategoryFilter] = useState("");
  const [maxDimFilter, setMaxDimFilter] = useState("");
  const [busyId, setBusyId] = useState(null);

  const loadLibrary = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      const params = new URLSearchParams();
      if (search.trim()) params.set("search", search.trim());
      if (formatFilter) params.set("format", formatFilter);
      if (categoryFilter) params.set("category", categoryFilter);
      const query = params.toString() ? `?${params.toString()}` : "";
      const data = await api.get(`/models/library${query}`);
      setModels(Array.isArray(data) ? data : []);
    } catch (err) {
      setError(err.message || "Failed to load model library.");
    } finally {
      setLoading(false);
    }
  }, [search, formatFilter, categoryFilter]);

  useEffect(() => {
    loadLibrary();
  }, [loadLibrary]);

  const categories = useMemo(() => {
    const set = new Set();
    models.forEach((m) => {
      if (m.category) set.add(m.category);
    });
    return Array.from(set).sort();
  }, [models]);

  const filteredModels = useMemo(() => {
    const maxDim = Number(maxDimFilter);
    if (!maxDimFilter || Number.isNaN(maxDim) || maxDim <= 0) return models;
    return models.filter(
      (m) => Number(m.dimXMm) <= maxDim && Number(m.dimYMm) <= maxDim && Number(m.dimZMm) <= maxDim
    );
  }, [models, maxDimFilter]);

  const handleToggleMyList = async (model) => {
    setBusyId(model.modelId);
    setError("");
    try {
      if (model.isInMyList) {
        await api.delete(`/models/${model.modelId}/my-list`);
      } else {
        await api.post(`/models/${model.modelId}/my-list`, {});
      }
      setModels((prev) =>
        prev.map((m) => (m.modelId === model.modelId ? { ...m, isInMyList: !model.isInMyList } : m))
      );
    } catch (err) {
      setError(err.message || "Failed to update your model list.");
    } finally {
      setBusyId(null);
    }
  };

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
          <Typography variant="h4">{texts.library.title}</Typography>
        </Box>
        <Button component={Link} to="/models/upload" variant="contained">
          Upload Model
        </Button>
      </Stack>

      <Paper sx={{ p: 2, mb: 3 }}>
        <Grid container spacing={2} alignItems="center">
          <Grid item xs={12} md={4}>
            <TextField
              fullWidth
              size="small"
              label="Search name or description"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              InputProps={{
                endAdornment: <SearchIcon fontSize="small" color="action" />,
              }}
            />
          </Grid>
          <Grid item xs={6} sm={4} md={2}>
            <FormControl fullWidth size="small">
              <InputLabel>Format</InputLabel>
              <Select
                label="Format"
                value={formatFilter}
                onChange={(e) => setFormatFilter(e.target.value)}
              >
                <MenuItem value="">All</MenuItem>
                <MenuItem value="STL">STL</MenuItem>
                <MenuItem value="OBJ">OBJ</MenuItem>
              </Select>
            </FormControl>
          </Grid>
          <Grid item xs={6} sm={4} md={3}>
            <FormControl fullWidth size="small">
              <InputLabel>Category</InputLabel>
              <Select
                label="Category"
                value={categoryFilter}
                onChange={(e) => setCategoryFilter(e.target.value)}
              >
                <MenuItem value="">All</MenuItem>
                {categories.map((cat) => (
                  <MenuItem key={cat} value={cat}>
                    {cat}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>
          </Grid>
          <Grid item xs={12} sm={4} md={3}>
            <TextField
              fullWidth
              size="small"
              type="number"
              label="Max dimension (mm)"
              value={maxDimFilter}
              onChange={(e) => setMaxDimFilter(e.target.value)}
              inputProps={{ min: 1 }}
            />
          </Grid>
        </Grid>
      </Paper>

      {error && (
        <Alert severity="error" sx={{ mb: 2 }}>
          {error}
        </Alert>
      )}

      {loading ? (
        <Box sx={{ display: "flex", justifyContent: "center", py: 6 }}>
          <CircularProgress />
        </Box>
      ) : filteredModels.length === 0 ? (
        <Paper sx={{ p: 4, textAlign: "center" }}>
          <Typography color="text.secondary">No public 3D models match your filters.</Typography>
        </Paper>
      ) : (
        <Grid container spacing={2.5}>
          {filteredModels.map((model) => (
            <Grid item xs={12} sm={6} lg={4} key={model.modelId}>
              <Card variant="outlined" sx={{ height: "100%", display: "flex", flexDirection: "column" }}>
                <CardContent sx={{ flexGrow: 1 }}>
                  <Stack direction="row" justifyContent="space-between" alignItems="flex-start" spacing={1}>
                    <Typography variant="h6" noWrap title={model.name}>
                      {model.name}
                    </Typography>
                    <Chip size="small" label={model.fileFormat} color="primary" variant="outlined" />
                  </Stack>

                  <Typography variant="caption" color="text.secondary" display="block" sx={{ mb: 1 }}>
                    {model.category || "Uncategorized"} | Owner: {model.ownerEmail}
                  </Typography>

                  <Typography
                    variant="body2"
                    color="text.secondary"
                    sx={{
                      mb: 1.5,
                      display: "-webkit-box",
                      WebkitLineClamp: 2,
                      WebkitBoxOrient: "vertical",
                      overflow: "hidden",
                      minHeight: 40,
                    }}
                  >
                    {model.description || "No description provided."}
                  </Typography>

                  <Stack direction="row" spacing={1} flexWrap="wrap" useFlexGap>
                    <Chip size="small" label={`${Number(model.volumeCm3).toFixed(2)} cm3`} />
                    <Chip
                      size="small"
                      label={`${Number(model.dimXMm).toFixed(1)} x ${Number(model.dimYMm).toFixed(1)} x ${Number(model.dimZMm).toFixed(1)} mm`}
                    />
                    <Chip size="small" label={formatBytes(model.fileSizeBytes)} />
                  </Stack>
                </CardContent>

                <CardActions sx={{ px: 2, pb: 2, justifyContent: "space-between" }}>
                  <Button
                    component={Link}
                    to={`/models/${model.modelId}`}
                    size="small"
                    startIcon={<VisibilityIcon />}
                  >
                    {texts.library.inspect}
                  </Button>

                  <Button
                    size="small"
                    variant={model.isInMyList ? "outlined" : "contained"}
                    color={model.isInMyList ? "inherit" : "secondary"}
                    disabled={busyId === model.modelId}
                    startIcon={model.isInMyList ? <PlaylistRemoveIcon /> : <PlaylistAddIcon />}
                    onClick={() => handleToggleMyList(model)}
                  >
                    {model.isInMyList ? "In My List" : "Add to My List"}
                  </Button>
                </CardActions>
              </Card>
            </Grid>
          ))}
        </Grid>
      )}
    </Box>
  );
}

export default ModelLibraryPage;
