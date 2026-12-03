import React, { useCallback, useEffect, useState } from "react";
import {
  Alert,
  Box,
  Button,
  Chip,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Grid,
  IconButton,
  Paper,
  Stack,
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
import AddIcon from "@mui/icons-material/Add";
import EditIcon from "@mui/icons-material/Edit";
import DeleteIcon from "@mui/icons-material/Delete";
import HistoryIcon from "@mui/icons-material/History";
import { api } from "../api/client";
import { useAuth } from "../context/AuthContext";
import { formatCurrency, formatDateShort } from "../utils/formatters";
import PriceHistoryChart from "../components/PriceHistoryChart";
import texts from "../locales/texts.json";

function MaterialsPage() {
  const { isAdmin } = useAuth();
  const [materials, setMaterials] = useState([]);
  const [priceLists, setPriceLists] = useState([]);
  const [selectedMaterial, setSelectedMaterial] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  // Material create/edit dialog
  const [matDialogOpen, setMatDialogOpen] = useState(false);
  const [editingMat, setEditingMat] = useState(null);
  const [matForm, setMatForm] = useState({
    materialName: "",
    materialDescription: "",
    materialMeasure: "g",
    materialDensity: "1.24",
    initialPrice: "0.05",
    priceDate: new Date().toISOString().slice(0, 10),
  });

  // Price entry create/edit dialog
  const [priceDialogOpen, setPriceDialogOpen] = useState(false);
  const [editingPrice, setEditingPrice] = useState(null);
  const [priceForm, setPriceForm] = useState({
    priceDate: new Date().toISOString().slice(0, 10),
    pricePrice: "0.05",
  });

  const loadMaterials = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      const data = await api.get("/catalog/materials");
      const list = Array.isArray(data) ? data : [];
      setMaterials(list);
      if (list.length > 0 && !selectedMaterial) {
        setSelectedMaterial(list[0]);
      } else if (selectedMaterial) {
        const refreshed = list.find((m) => m.materialId === selectedMaterial.materialId);
        setSelectedMaterial(refreshed || list[0] || null);
      }
    } catch (err) {
      setError(err.message || "Failed to load materials.");
    } finally {
      setLoading(false);
    }
  }, [selectedMaterial]);

  const loadPriceHistory = useCallback(async (materialId) => {
    if (!materialId) {
      setPriceLists([]);
      return;
    }
    try {
      const data = await api.get(`/catalog/pricelists?materialId=${materialId}`);
      setPriceLists(Array.isArray(data) ? data : []);
    } catch (err) {
      setError(err.message || "Failed to load price history.");
    }
  }, []);

  useEffect(() => {
    loadMaterials();
  }, []);

  useEffect(() => {
    if (selectedMaterial) {
      loadPriceHistory(selectedMaterial.materialId);
    }
  }, [selectedMaterial, loadPriceHistory]);

  const openCreateMaterial = () => {
    setEditingMat(null);
    setMatForm({
      materialName: "",
      materialDescription: "",
      materialMeasure: "g",
      materialDensity: "1.24",
      initialPrice: "0.05",
      priceDate: new Date().toISOString().slice(0, 10),
    });
    setMatDialogOpen(true);
  };

  const openEditMaterial = (mat) => {
    setEditingMat(mat);
    setMatForm({
      materialName: mat.materialName,
      materialDescription: mat.materialDescription || "",
      materialMeasure: mat.materialMeasure || "",
      materialDensity: mat.materialDensity ?? "",
      initialPrice: "",
      priceDate: "",
    });
    setMatDialogOpen(true);
  };

  const handleSaveMaterial = async (e) => {
    e.preventDefault();
    setError("");
    try {
      if (editingMat) {
        await api.put(`/catalog/materials/${editingMat.materialId}`, {
          materialName: matForm.materialName.trim(),
          materialDescription: matForm.materialDescription.trim() || null,
          materialMeasure: matForm.materialMeasure.trim() || null,
          materialDensity: matForm.materialDensity ? Number(matForm.materialDensity) : null,
        });
      } else {
        await api.post("/catalog/materials", {
          materialName: matForm.materialName.trim(),
          materialDescription: matForm.materialDescription.trim() || null,
          materialMeasure: matForm.materialMeasure.trim() || null,
          materialDensity: matForm.materialDensity ? Number(matForm.materialDensity) : null,
          initialPrice: Number(matForm.initialPrice),
          priceDate: matForm.priceDate || null,
        });
      }
      setMatDialogOpen(false);
      await loadMaterials();
    } catch (err) {
      setError(err.message || "Failed to save material.");
    }
  };

  const handleDeleteMaterial = async (mat) => {
    setError("");
    try {
      await api.delete(`/catalog/materials/${mat.materialId}`);
      await loadMaterials();
    } catch (err) {
      setError(err.message || "Failed to delete material.");
    }
  };

  const openCreatePrice = () => {
    setEditingPrice(null);
    setPriceForm({
      priceDate: new Date().toISOString().slice(0, 10),
      pricePrice: selectedMaterial?.latestPrice ?? "0.05",
    });
    setPriceDialogOpen(true);
  };

  const openEditPrice = (entry) => {
    setEditingPrice(entry);
    setPriceForm({
      priceDate: formatDateShort(entry.priceDate),
      pricePrice: String(entry.pricePrice),
    });
    setPriceDialogOpen(true);
  };

  const handleSavePrice = async (e) => {
    e.preventDefault();
    if (!selectedMaterial) return;
    setError("");
    try {
      if (editingPrice) {
        await api.put("/catalog/pricelists", {
          materialId: selectedMaterial.materialId,
          originalPriceDate: editingPrice.priceDate,
          originalPricePrice: editingPrice.pricePrice,
          newPriceDate: priceForm.priceDate,
          newPricePrice: Number(priceForm.pricePrice),
        });
      } else {
        await api.post("/catalog/pricelists", {
          materialId: selectedMaterial.materialId,
          priceDate: priceForm.priceDate,
          pricePrice: Number(priceForm.pricePrice),
        });
      }
      setPriceDialogOpen(false);
      await Promise.all([loadMaterials(), loadPriceHistory(selectedMaterial.materialId)]);
    } catch (err) {
      setError(err.message || "Failed to save price entry.");
    }
  };

  const handleDeletePrice = async (entry) => {
    if (!selectedMaterial) return;
    setError("");
    try {
      const params = new URLSearchParams({
        materialId: String(selectedMaterial.materialId),
        priceDate: formatDateShort(entry.priceDate),
        pricePrice: String(entry.pricePrice),
      });
      await api.delete(`/catalog/pricelists?${params.toString()}`);
      await Promise.all([loadMaterials(), loadPriceHistory(selectedMaterial.materialId)]);
    } catch (err) {
      setError(err.message || "Failed to delete price entry.");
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
          <Typography variant="h4">{texts.materials.title}</Typography>
        </Box>
        <Button variant="contained" startIcon={<AddIcon />} onClick={openCreateMaterial}>
          {texts.materials.addMaterial}
        </Button>
      </Stack>

      {error && (
        <Alert severity="error" sx={{ mb: 2 }}>
          {error}
        </Alert>
      )}

      {loading ? (
        <Box sx={{ display: "flex", justifyContent: "center", py: 6 }}>
          <CircularProgress />
        </Box>
      ) : (
        <Grid container spacing={3}>
          <Grid item xs={12} lg={7}>
            <TableContainer component={Paper}>
              <Table size="small">
                <TableHead>
                  <TableRow>
                    <TableCell>Name</TableCell>
                    <TableCell>Measure</TableCell>
                    <TableCell align="right">Density (g/cm3)</TableCell>
                    <TableCell align="right">Latest Price</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {materials.map((mat) => (
                    <TableRow
                      key={mat.materialId}
                      hover
                      selected={selectedMaterial?.materialId === mat.materialId}
                      onClick={() => setSelectedMaterial(mat)}
                      sx={{ cursor: "pointer" }}
                    >
                      <TableCell>
                        <Typography variant="body2" fontWeight={600}>
                          {mat.materialName}
                        </Typography>
                        {mat.materialDescription && (
                          <Typography variant="caption" color="text.secondary" display="block">
                            {mat.materialDescription}
                          </Typography>
                        )}
                      </TableCell>
                      <TableCell>{mat.materialMeasure || "-"}</TableCell>
                      <TableCell align="right">
                        {mat.materialDensity !== null && mat.materialDensity !== undefined
                          ? Number(mat.materialDensity).toFixed(2)
                          : "-"}
                      </TableCell>
                      <TableCell align="right">{formatCurrency(mat.latestPrice)}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
          </Grid>

          <Grid item xs={12} lg={5}>
            <Paper sx={{ p: 2.5 }}>
              <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ mb: 2 }}>
                <Box>
                  <Typography variant="h6">
                    {texts.materials.priceHistoryTitle} {selectedMaterial ? `- ${selectedMaterial.materialName}` : ""}
                  </Typography>
                </Box>
                {isAdmin && selectedMaterial && (
                  <Button size="small" variant="outlined" startIcon={<AddIcon />} onClick={openCreatePrice}>
                    {texts.materials.addPrice}
                  </Button>
                )}
              </Stack>

              {priceLists.length === 0 ? (
                <Typography variant="body2" color="text.secondary">
                  {texts.materials.noPrices}
                </Typography>
              ) : (
                <>
                  <PriceHistoryChart entries={priceLists} />
                  <TableContainer>
                  <Table size="small">
                    <TableHead>
                      <TableRow>
                        <TableCell>Effective Date</TableCell>
                        <TableCell align="right">Unit Price</TableCell>
                        {isAdmin && <TableCell align="right">Actions</TableCell>}
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {priceLists.map((entry, idx) => (
                        <TableRow key={`${entry.priceDate}-${entry.pricePrice}-${idx}`} hover>
                          <TableCell>{formatDateShort(entry.priceDate)}</TableCell>
                          <TableCell align="right">{formatCurrency(entry.pricePrice)}</TableCell>
                          {isAdmin && (
                            <TableCell align="right">
                              <IconButton size="small" onClick={() => openEditPrice(entry)}>
                                <EditIcon fontSize="small" />
                              </IconButton>
                              <IconButton
                                size="small"
                                color="error"
                                onClick={() => handleDeletePrice(entry)}
                              >
                                <DeleteIcon fontSize="small" />
                              </IconButton>
                            </TableCell>
                          )}
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </TableContainer>
                </>
              )}
            </Paper>
          </Grid>
        </Grid>
      )}

      <Dialog open={matDialogOpen} onClose={() => setMatDialogOpen(false)} fullWidth maxWidth="xs">
        <Box component="form" onSubmit={handleSaveMaterial}>
          <DialogTitle>{editingMat ? "Edit Material" : "Add Material"}</DialogTitle>
          <DialogContent>
            <Stack spacing={2} sx={{ mt: 1 }}>
              <TextField
                label="Material Name"
                value={matForm.materialName}
                onChange={(e) => setMatForm((p) => ({ ...p, materialName: e.target.value }))}
                required
                fullWidth
                size="small"
                inputProps={{ maxLength: 50 }}
              />
              <TextField
                label="Description"
                value={matForm.materialDescription}
                onChange={(e) => setMatForm((p) => ({ ...p, materialDescription: e.target.value }))}
                fullWidth
                size="small"
                inputProps={{ maxLength: 400 }}
              />
              <Stack direction="row" spacing={2}>
                <TextField
                  label="Measure Unit"
                  value={matForm.materialMeasure}
                  onChange={(e) => setMatForm((p) => ({ ...p, materialMeasure: e.target.value }))}
                  fullWidth
                  size="small"
                  placeholder="g, kg, cm3"
                  inputProps={{ maxLength: 20 }}
                />
                <TextField
                  label="Density (g/cm3)"
                  type="number"
                  value={matForm.materialDensity}
                  onChange={(e) => setMatForm((p) => ({ ...p, materialDensity: e.target.value }))}
                  fullWidth
                  size="small"
                  inputProps={{ min: 0.0001, step: "0.01" }}
                />
              </Stack>
              {!editingMat && (
                <Stack direction="row" spacing={2}>
                  <TextField
                    label="Initial Price ($)"
                    type="number"
                    value={matForm.initialPrice}
                    onChange={(e) => setMatForm((p) => ({ ...p, initialPrice: e.target.value }))}
                    required
                    fullWidth
                    size="small"
                    inputProps={{ min: 0, step: "0.01" }}
                  />
                  <TextField
                    label="Price Date"
                    type="date"
                    value={matForm.priceDate}
                    onChange={(e) => setMatForm((p) => ({ ...p, priceDate: e.target.value }))}
                    fullWidth
                    size="small"
                    InputLabelProps={{ shrink: true }}
                  />
                </Stack>
              )}
            </Stack>
          </DialogContent>
          <DialogActions>
            <Button onClick={() => setMatDialogOpen(false)}>Cancel</Button>
            <Button type="submit" variant="contained">
              Save
            </Button>
          </DialogActions>
        </Box>
      </Dialog>

      <Dialog open={priceDialogOpen} onClose={() => setPriceDialogOpen(false)} fullWidth maxWidth="xs">
        <Box component="form" onSubmit={handleSavePrice}>
          <DialogTitle>{editingPrice ? "Edit Price Entry" : "Add Price Entry"}</DialogTitle>
          <DialogContent>
            <Stack spacing={2} sx={{ mt: 1 }}>
              <TextField
                label="Effective Date"
                type="date"
                value={priceForm.priceDate}
                onChange={(e) => setPriceForm((p) => ({ ...p, priceDate: e.target.value }))}
                required
                fullWidth
                size="small"
                InputLabelProps={{ shrink: true }}
              />
              <TextField
                label="Unit Price ($)"
                type="number"
                value={priceForm.pricePrice}
                onChange={(e) => setPriceForm((p) => ({ ...p, pricePrice: e.target.value }))}
                required
                fullWidth
                size="small"
                inputProps={{ min: 0, step: "0.01" }}
              />
            </Stack>
          </DialogContent>
          <DialogActions>
            <Button onClick={() => setPriceDialogOpen(false)}>Cancel</Button>
            <Button type="submit" variant="contained">
              Save
            </Button>
          </DialogActions>
        </Box>
      </Dialog>
    </Box>
  );
}

export default MaterialsPage;
