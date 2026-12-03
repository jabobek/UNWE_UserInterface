import React, { useCallback, useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import {
  Alert,
  Box,
  Button,
  Checkbox,
  Chip,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Divider,
  FormControl,
  FormControlLabel,
  Grid,
  IconButton,
  InputLabel,
  ListItemText,
  MenuItem,
  OutlinedInput,
  Paper,
  Select,
  Stack,
  Switch,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TextField,
  Tooltip,
  Typography,
} from "@mui/material";
import DownloadIcon from "@mui/icons-material/Download";
import EditIcon from "@mui/icons-material/Edit";
import CalculateIcon from "@mui/icons-material/Calculate";
import AddIcon from "@mui/icons-material/Add";
import DeleteIcon from "@mui/icons-material/Delete";
import PlaylistAddIcon from "@mui/icons-material/PlaylistAdd";
import PlaylistRemoveIcon from "@mui/icons-material/PlaylistRemove";
import { api } from "../api/client";
import ModelViewer3D from "../components/ModelViewer3D";
import { formatBytes, formatCurrency, formatDateShort } from "../utils/formatters";
import texts from "../locales/texts.json";

function ModelDetailPage() {
  const { id } = useParams();

  const [model, setModel] = useState(null);
  const [materials, setMaterials] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [successMsg, setSuccessMsg] = useState("");

  // Costing state (always calculated across all materials)
  const [infillPercent, setInfillPercent] = useState(100);
  const [wasteFactorPercent, setWasteFactorPercent] = useState(0);
  const [quantity, setQuantity] = useState(1);
  const [asOfDate, setAsOfDate] = useState(() => new Date().toISOString().slice(0, 10));
  const [calcResult, setCalcResult] = useState(null);

  // Owner edit dialog
  const [editDialogOpen, setEditDialogOpen] = useState(false);
  const [editName, setEditName] = useState("");
  const [editDescription, setEditDescription] = useState("");
  const [editCategory, setEditCategory] = useState("");
  const [editIsPublic, setEditIsPublic] = useState(false);
  const [editDefaultMatId, setEditDefaultMatId] = useState("");
  const [savingEdit, setSavingEdit] = useState(false);

  const loadData = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      const [modelData, materialsData] = await Promise.all([
        api.get(`/models/${id}`),
        api.get("/catalog/materials"),
      ]);
      setModel(modelData);
      setMaterials(Array.isArray(materialsData) ? materialsData : []);
    } catch (err) {
      setError(err.message || "Failed to load 3D model details.");
    } finally {
      setLoading(false);
    }
  }, [id]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const handleRunCalculation = useCallback(async () => {
    if (!model || materials.length === 0) {
      setCalcResult(null);
      return;
    }
    setError("");
    try {
      const payload = {
        modelId: Number(id),
        materialIds: materials.map((m) => Number(m.materialId)),
        infillPercent: Math.max(1, Math.min(100, Number(infillPercent) || 100)),
        wasteFactorPercent: Math.max(0, Number(wasteFactorPercent) || 0),
        quantity: Math.max(1, Number(quantity) || 1),
        asOfDate: asOfDate || null,
        additionalExpenses: [],
      };
      const result = await api.post("/bom/calculate-model", payload);
      setCalcResult(result);
    } catch (err) {
      setError(err.message || "Cost calculation failed.");
    }
  }, [id, model, materials, infillPercent, wasteFactorPercent, quantity, asOfDate]);

  useEffect(() => {
    if (!model || materials.length === 0) return;
    const timer = setTimeout(() => {
      handleRunCalculation();
    }, 200);
    return () => clearTimeout(timer);
  }, [model, materials, handleRunCalculation]);

  const handleDownloadSource = async () => {
    if (!model?.isOwner) return;
    setError("");
    try {
      const blob = await api.get(`/models/${model.modelId}/download`, { responseType: "blob" });
      const url = URL.createObjectURL(blob);
      const link = document.createElement("a");
      link.href = url;
      link.download = `${model.name}.${model.fileFormat.toLowerCase()}`;
      document.body.appendChild(link);
      link.click();
      document.body.removeChild(link);
      URL.revokeObjectURL(url);
    } catch (err) {
      setError(err.message || "Failed to download source file.");
    }
  };

  const handleToggleMyList = async () => {
    if (!model) return;
    try {
      if (model.isInMyList) {
        await api.delete(`/models/${model.modelId}/my-list`);
      } else {
        await api.post(`/models/${model.modelId}/my-list`, {});
      }
      setModel((prev) => ({ ...prev, isInMyList: !prev.isInMyList }));
    } catch (err) {
      setError(err.message || "Failed to update list.");
    }
  };

  const openEditDialog = () => {
    setEditName(model.name);
    setEditDescription(model.description || "");
    setEditCategory(model.category || "");
    setEditIsPublic(model.isPublic);
    setEditDefaultMatId(model.defaultMaterialId || "");
    setEditDialogOpen(true);
  };

  const handleSaveEdit = async (e) => {
    e.preventDefault();
    setSavingEdit(true);
    setError("");
    try {
      const updated = await api.put(`/models/${model.modelId}`, {
        name: editName.trim(),
        description: editDescription.trim() || null,
        category: editCategory.trim() || null,
        isPublic: editIsPublic,
        defaultMaterialId: editDefaultMatId ? Number(editDefaultMatId) : null,
        linkedProductId: null,
      });
      setModel(updated);
      setEditDialogOpen(false);
      setSuccessMsg("Model metadata updated.");
    } catch (err) {
      setError(err.message || "Failed to update model.");
    } finally {
      setSavingEdit(false);
    }
  };

  if (loading) {
    return (
      <Box sx={{ display: "flex", justifyContent: "center", py: 6 }}>
        <CircularProgress />
      </Box>
    );
  }

  if (!model) {
    return <Alert severity="error">{error || "Model not found."}</Alert>;
  }

  return (
    <Box>
      <Stack
        direction={{ xs: "column", md: "row" }}
        justifyContent="space-between"
        alignItems={{ xs: "flex-start", md: "center" }}
        spacing={2}
        sx={{ mb: 3 }}
      >
        <Box>
          <Stack direction="row" spacing={1} alignItems="center" flexWrap="wrap">
            <Typography variant="h4">{model.name}</Typography>
            <Chip size="small" label={model.fileFormat} color="primary" />
            <Chip size="small" label={model.isPublic ? "Public" : "Private"} variant="outlined" />
          </Stack>
          <Typography variant="body2" color="text.secondary">
            {model.category || "Uncategorized"} | Owner: {model.ownerEmail} | Uploaded{" "}
            {formatDateShort(model.createdAt)}
          </Typography>
        </Box>

        <Stack direction="row" spacing={1} flexWrap="wrap" useFlexGap>
          <Button
            variant={model.isInMyList ? "outlined" : "contained"}
            color={model.isInMyList ? "inherit" : "secondary"}
            startIcon={model.isInMyList ? <PlaylistRemoveIcon /> : <PlaylistAddIcon />}
            onClick={handleToggleMyList}
          >
            {model.isInMyList ? "In My List" : "Add to My List"}
          </Button>

          {model.isOwner && (
            <Button variant="outlined" startIcon={<EditIcon />} onClick={openEditDialog}>
              Edit
            </Button>
          )}

          <Tooltip
            title={
              model.isOwner
                ? "Download original 3D file"
                : "Source file download is restricted to the model owner"
            }
          >
            <span>
              <Button
                variant="contained"
                startIcon={<DownloadIcon />}
                disabled={!model.isOwner}
                onClick={handleDownloadSource}
              >
                Download {model.fileFormat}
              </Button>
            </span>
          </Tooltip>
        </Stack>
      </Stack>

      {error && (
        <Alert severity="error" sx={{ mb: 2 }}>
          {error}
        </Alert>
      )}
      {successMsg && (
        <Alert severity="success" sx={{ mb: 2 }}>
          {successMsg}
        </Alert>
      )}

      <Grid container spacing={3}>
        <Grid item xs={12} lg={7}>
          <ModelViewer3D
            modelUrl={`/models/${model.modelId}/preview`}
            fileFormat={model.fileFormat}
            height={480}
          />
        </Grid>

        <Grid item xs={12} lg={5}>
          <Paper sx={{ p: 2.5, height: "100%" }}>
            <Typography variant="h6" sx={{ mb: 1.5 }}>
              {texts.modelDetail.parametersTitle}
            </Typography>
            <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
              {model.description || "No description provided."}
            </Typography>
            <Divider sx={{ mb: 2 }} />
            <Grid container spacing={1.5}>
              <Grid item xs={6}>
                <Typography variant="caption" color="text.secondary">
                  Volume
                </Typography>
                <Typography variant="subtitle1" fontWeight={600}>
                  {Number(model.volumeCm3).toFixed(3)} cm3
                </Typography>
              </Grid>
              <Grid item xs={6}>
                <Typography variant="caption" color="text.secondary">
                  Surface Area
                </Typography>
                <Typography variant="subtitle1" fontWeight={600}>
                  {Number(model.surfaceAreaCm2).toFixed(2)} cm2
                </Typography>
              </Grid>
              <Grid item xs={6}>
                <Typography variant="caption" color="text.secondary">
                  Dimensions (X x Y x Z)
                </Typography>
                <Typography variant="subtitle1" fontWeight={600}>
                  {Number(model.dimXMm).toFixed(1)} x {Number(model.dimYMm).toFixed(1)} x{" "}
                  {Number(model.dimZMm).toFixed(1)} mm
                </Typography>
              </Grid>
              <Grid item xs={6}>
                <Typography variant="caption" color="text.secondary">
                  Triangles
                </Typography>
                <Typography variant="subtitle1" fontWeight={600}>
                  {Number(model.triangleCount).toLocaleString()}
                </Typography>
              </Grid>
              <Grid item xs={6}>
                <Typography variant="caption" color="text.secondary">
                  File Size
                </Typography>
                <Typography variant="subtitle1" fontWeight={600}>
                  {formatBytes(model.fileSizeBytes)}
                </Typography>
              </Grid>
            </Grid>
          </Paper>
        </Grid>

        <Grid item xs={12}>
          <Paper sx={{ p: 3 }}>
            <Box sx={{ mb: 2.5 }}>
              <Typography variant="h6">{texts.modelDetail.pricingTitle}</Typography>
            </Box>

            <Grid container spacing={2} alignItems="center">
              <Grid item xs={6} sm={3}>
                <TextField
                  label={texts.modelDetail.infill}
                  type="number"
                  size="small"
                  fullWidth
                  value={infillPercent}
                  onChange={(e) => setInfillPercent(e.target.value)}
                  inputProps={{ min: 1, max: 100 }}
                />
              </Grid>

              <Grid item xs={6} sm={3}>
                <TextField
                  label={texts.modelDetail.waste}
                  type="number"
                  size="small"
                  fullWidth
                  value={wasteFactorPercent}
                  onChange={(e) => setWasteFactorPercent(e.target.value)}
                  inputProps={{ min: 0, max: 500 }}
                />
              </Grid>

              <Grid item xs={6} sm={3}>
                <TextField
                  label={texts.modelDetail.batchQty}
                  type="number"
                  size="small"
                  fullWidth
                  value={quantity}
                  onChange={(e) => setQuantity(e.target.value)}
                  inputProps={{ min: 1 }}
                />
              </Grid>

              <Grid item xs={6} sm={3}>
                <TextField
                  label={texts.modelDetail.priceDate}
                  type="date"
                  size="small"
                  fullWidth
                  value={asOfDate}
                  onChange={(e) => setAsOfDate(e.target.value)}
                  InputLabelProps={{ shrink: true }}
                />
              </Grid>
            </Grid>

            {calcResult && (
              <TableContainer sx={{ mt: 3 }}>
                <Table size="small">
                  <TableHead>
                    <TableRow>
                      <TableCell>Material</TableCell>
                      <TableCell align="right">Density (g/cm3)</TableCell>
                      <TableCell align="right">Unit Price</TableCell>
                      <TableCell align="right">Weight / Unit (g)</TableCell>
                      <TableCell align="right">BOM Qty / Unit</TableCell>
                      <TableCell align="right">Cost / Unit</TableCell>
                      <TableCell align="right">Total ({calcResult.quantity})</TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {calcResult.estimates.map((est) => (
                      <TableRow key={est.materialId} hover>
                        <TableCell fontWeight={600}>{est.materialName}</TableCell>
                        <TableCell align="right">{Number(est.materialDensity).toFixed(2)}</TableCell>
                        <TableCell align="right">
                          {formatCurrency(est.latestUnitPrice)} / {est.materialMeasure || "unit"}
                        </TableCell>
                        <TableCell align="right">{Number(est.weightGramsPerUnit).toFixed(2)}</TableCell>
                        <TableCell align="right">
                          {Number(est.bomQuantityPerUnit).toFixed(3)} {est.materialMeasure || ""}
                        </TableCell>
                        <TableCell align="right" sx={{ fontWeight: 700, color: "primary.main" }}>
                          {formatCurrency(est.totalCostPerUnit)}
                        </TableCell>
                        <TableCell align="right" sx={{ fontWeight: 700 }}>
                          {formatCurrency(est.grandTotalCost)}
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </TableContainer>
            )}
          </Paper>
        </Grid>
      </Grid>

      <Dialog open={editDialogOpen} onClose={() => setEditDialogOpen(false)} fullWidth maxWidth="sm">
        <Box component="form" onSubmit={handleSaveEdit}>
          <DialogTitle>Edit Model Metadata</DialogTitle>
          <DialogContent>
            <Stack spacing={2} sx={{ mt: 1 }}>
              <TextField
                label="Model Name"
                value={editName}
                onChange={(e) => setEditName(e.target.value)}
                required
                fullWidth
                size="small"
                inputProps={{ maxLength: 150 }}
              />
              <TextField
                label="Description"
                value={editDescription}
                onChange={(e) => setEditDescription(e.target.value)}
                fullWidth
                multiline
                rows={2}
                size="small"
                inputProps={{ maxLength: 1000 }}
              />
              <TextField
                label="Category"
                value={editCategory}
                onChange={(e) => setEditCategory(e.target.value)}
                fullWidth
                size="small"
                inputProps={{ maxLength: 100 }}
              />
              <FormControl fullWidth size="small">
                <InputLabel>Default Material</InputLabel>
                <Select
                  label="Default Material"
                  value={editDefaultMatId}
                  onChange={(e) => setEditDefaultMatId(e.target.value)}
                >
                  <MenuItem value="">None</MenuItem>
                  {materials.map((m) => (
                    <MenuItem key={m.materialId} value={m.materialId}>
                      {m.materialName}
                    </MenuItem>
                  ))}
                </Select>
              </FormControl>
              <FormControlLabel
                control={
                  <Switch
                    checked={editIsPublic}
                    onChange={(e) => setEditIsPublic(e.target.checked)}
                  />
                }
                label="Public in Internal Library"
              />
            </Stack>
          </DialogContent>
          <DialogActions>
            <Button onClick={() => setEditDialogOpen(false)}>Cancel</Button>
            <Button type="submit" variant="contained" disabled={savingEdit}>
              {savingEdit ? "Saving..." : "Save Changes"}
            </Button>
          </DialogActions>
        </Box>
      </Dialog>
    </Box>
  );
}

export default ModelDetailPage;
