import React, { useCallback, useEffect, useState } from "react";
import { useSearchParams } from "react-router-dom";
import {
  Alert,
  Box,
  Button,
  CircularProgress,
  Divider,
  FormControl,
  Grid,
  IconButton,
  InputLabel,
  MenuItem,
  Paper,
  Select,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TextField,
  Typography,
} from "@mui/material";
import AddIcon from "@mui/icons-material/Add";
import DeleteIcon from "@mui/icons-material/Delete";
import DownloadIcon from "@mui/icons-material/Download";
import CalculateIcon from "@mui/icons-material/Calculate";
import { api } from "../api/client";
import { downloadCsv, formatCurrency, formatDateShort } from "../utils/formatters";

function CalculatorPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const initialProductId = searchParams.get("productId") || "";

  const [products, setProducts] = useState([]);
  const [materials, setMaterials] = useState([]);
  const [expensesCatalog, setExpensesCatalog] = useState([]);
  const [selectedProductId, setSelectedProductId] = useState(initialProductId);
  const [asOfDate, setAsOfDate] = useState(() => new Date().toISOString().slice(0, 10));
  const [quantity, setQuantity] = useState(1);

  const [breakdown, setBreakdown] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  // Add/update BOM material line
  const [newMatId, setNewMatId] = useState("");
  const [newMatQty, setNewMatQty] = useState("1");

  // Add/update product expense line
  const [newExpId, setNewExpId] = useState("");
  const [newExpValue, setNewExpValue] = useState("10");

  useEffect(() => {
    let active = true;
    async function init() {
      setLoading(true);
      try {
        const [prodData, matData, expData] = await Promise.all([
          api.get("/catalog/products"),
          api.get("/catalog/materials"),
          api.get("/catalog/expenses"),
        ]);
        if (!active) return;
        const prods = Array.isArray(prodData) ? prodData : [];
        const mats = Array.isArray(matData) ? matData : [];
        const exps = Array.isArray(expData) ? expData : [];
        setProducts(prods);
        setMaterials(mats);
        setExpensesCatalog(exps);

        if (!selectedProductId && prods.length > 0) {
          setSelectedProductId(String(prods[0].productId));
        }
        if (mats.length > 0) setNewMatId(String(mats[0].materialId));
        if (exps.length > 0) setNewExpId(String(exps[0].expenseId));
      } catch (err) {
        if (active) setError(err.message || "Failed to load catalog data.");
      } finally {
        if (active) setLoading(false);
      }
    }
    init();
    return () => {
      active = false;
    };
  }, []);

  const loadBreakdown = useCallback(async () => {
    if (!selectedProductId) {
      setBreakdown(null);
      return;
    }
    setError("");
    try {
      const params = new URLSearchParams({
        quantity: String(Math.max(1, Number(quantity) || 1)),
      });
      if (asOfDate) params.set("asOfDate", asOfDate);
      const data = await api.get(`/bom/products/${selectedProductId}?${params.toString()}`);
      setBreakdown(data);
    } catch (err) {
      setError(err.message || "Failed to calculate product BOM.");
    }
  }, [selectedProductId, asOfDate, quantity]);

  useEffect(() => {
    loadBreakdown();
  }, [loadBreakdown]);

  const handleProductChange = (val) => {
    setSelectedProductId(val);
    setSearchParams(val ? { productId: val } : {});
  };

  const handleUpsertBomItem = async (e) => {
    e.preventDefault();
    if (!selectedProductId || !newMatId) return;
    setError("");
    try {
      await api.put(`/bom/products/${selectedProductId}/items`, {
        materialId: Number(newMatId),
        quantity: Number(newMatQty),
      });
      await loadBreakdown();
    } catch (err) {
      setError(err.message || "Failed to update BOM item.");
    }
  };

  const handleDeleteBomItem = async (materialId) => {
    setError("");
    try {
      await api.delete(`/bom/products/${selectedProductId}/items/${materialId}`);
      await loadBreakdown();
    } catch (err) {
      setError(err.message || "Failed to remove BOM item.");
    }
  };

  const handleUpsertExpense = async (e) => {
    e.preventDefault();
    if (!selectedProductId || !newExpId) return;
    setError("");
    try {
      await api.put(`/bom/products/${selectedProductId}/expenses`, {
        expenseId: Number(newExpId),
        expenseValue: Number(newExpValue),
      });
      await loadBreakdown();
    } catch (err) {
      setError(err.message || "Failed to update product expense.");
    }
  };

  const handleDeleteExpense = async (expenseId) => {
    setError("");
    try {
      await api.delete(`/bom/products/${selectedProductId}/expenses/${expenseId}`);
      await loadBreakdown();
    } catch (err) {
      setError(err.message || "Failed to remove product expense.");
    }
  };

  const handleExportCsv = () => {
    if (!breakdown) return;
    const headers = ["Type", "Name", "Measure", "Qty / Unit", "Unit Price", "Effective Date", "Line Total ($)"];
    const rows = [
      ...breakdown.materials.map((m) => [
        "Material",
        m.materialName,
        m.materialMeasure || "",
        m.bomQty,
        m.unitPrice,
        formatDateShort(m.effectivePriceDate),
        m.lineMaterialCost,
      ]),
      ...breakdown.expenses.map((ex) => [
        "Expense",
        ex.expenseName,
        "fixed",
        1,
        ex.expenseValue,
        formatDateShort(breakdown.calculationDate),
        ex.expenseValue,
      ]),
      ["Summary", "Batch Quantity", "", breakdown.quantity, "", "", ""],
      ["Summary", "Total Material Cost", "", "", "", "", breakdown.totalMaterialCost],
      ["Summary", "Total Fixed Expenses", "", "", "", "", breakdown.totalOtherExpenses],
      ["Summary", "Grand Total Cost", "", "", "", "", breakdown.grandTotalCost],
      ["Summary", "Unit Total Cost", "", "", "", "", breakdown.unitTotalCost],
    ];
    downloadCsv(`bom_${breakdown.productId}_qty${breakdown.quantity}.csv`, headers, rows);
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
          <Typography variant="h4">BOM Cost Calculator</Typography>
          <Typography variant="body2" color="text.secondary">
            Edit product BOM, calculate batch pricing as of a specific date, and export to CSV
          </Typography>
        </Box>
        {breakdown && (
          <Button variant="outlined" startIcon={<DownloadIcon />} onClick={handleExportCsv}>
            Export CSV
          </Button>
        )}
      </Stack>

      <Paper sx={{ p: 2.5, mb: 3 }}>
        <Grid container spacing={2} alignItems="center">
          <Grid item xs={12} md={5}>
            <FormControl fullWidth size="small">
              <InputLabel>Product</InputLabel>
              <Select
                label="Product"
                value={selectedProductId}
                onChange={(e) => handleProductChange(e.target.value)}
              >
                {products.map((p) => (
                  <MenuItem key={p.productId} value={String(p.productId)}>
                    {p.productName} (#{p.productId})
                  </MenuItem>
                ))}
              </Select>
            </FormControl>
          </Grid>

          <Grid item xs={6} sm={4} md={3}>
            <TextField
              label="Calculation Date (AsOfDate)"
              type="date"
              size="small"
              fullWidth
              value={asOfDate}
              onChange={(e) => setAsOfDate(e.target.value)}
              InputLabelProps={{ shrink: true }}
            />
          </Grid>

          <Grid item xs={6} sm={4} md={2}>
            <TextField
              label="Batch Quantity"
              type="number"
              size="small"
              fullWidth
              value={quantity}
              onChange={(e) => setQuantity(e.target.value)}
              inputProps={{ min: 1 }}
            />
          </Grid>

          <Grid item xs={12} sm={4} md={2}>
            <Button
              variant="contained"
              fullWidth
              startIcon={<CalculateIcon />}
              onClick={loadBreakdown}
            >
              Recalculate
            </Button>
          </Grid>
        </Grid>

        <Stack direction="row" spacing={1} sx={{ mt: 1.5 }} flexWrap="wrap" useFlexGap>
          <Typography variant="caption" color="text.secondary" sx={{ alignSelf: "center" }}>
            Quick batch:
          </Typography>
          {[1, 10, 50, 100].map((preset) => (
            <Button
              key={preset}
              size="small"
              variant={Number(quantity) === preset ? "contained" : "outlined"}
              onClick={() => setQuantity(preset)}
            >
              {preset} pcs
            </Button>
          ))}
        </Stack>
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
      ) : !breakdown ? (
        <Paper sx={{ p: 4, textAlign: "center" }}>
          <Typography color="text.secondary">Select a product to view its BOM breakdown.</Typography>
        </Paper>
      ) : (
        <Grid container spacing={3}>
          <Grid item xs={12} md={4}>
            <Paper sx={{ p: 2.5 }}>
              <Typography variant="subtitle2" color="text.secondary">
                Unit Material Cost
              </Typography>
              <Typography variant="h5" sx={{ mb: 1.5 }}>
                {formatCurrency(breakdown.unitMaterialCost)}
              </Typography>

              <Typography variant="subtitle2" color="text.secondary">
                Total Material Cost ({breakdown.quantity} pcs)
              </Typography>
              <Typography variant="h6" sx={{ mb: 1.5 }}>
                {formatCurrency(breakdown.totalMaterialCost)}
              </Typography>

              <Typography variant="subtitle2" color="text.secondary">
                Fixed Other Expenses
              </Typography>
              <Typography variant="h6" sx={{ mb: 1.5 }}>
                {formatCurrency(breakdown.totalOtherExpenses)}
              </Typography>

              <Divider sx={{ my: 1.5 }} />

              <Typography variant="subtitle2" color="text.secondary">
                Grand Total ({breakdown.quantity} pcs)
              </Typography>
              <Typography variant="h4" color="primary.main" sx={{ mb: 1 }}>
                {formatCurrency(breakdown.grandTotalCost)}
              </Typography>

              <Typography variant="body2" fontWeight={600}>
                Effective Cost per Unit: {formatCurrency(breakdown.unitTotalCost)}
              </Typography>
            </Paper>
          </Grid>

          <Grid item xs={12} md={8}>
            <Stack spacing={3}>
              <Paper sx={{ p: 2.5 }}>
                <Typography variant="h6" sx={{ mb: 2 }}>
                  BOM Materials (per 1 unit)
                </Typography>

                <Box component="form" onSubmit={handleUpsertBomItem} sx={{ mb: 2 }}>
                  <Stack direction={{ xs: "column", sm: "row" }} spacing={1.5}>
                    <FormControl size="small" fullWidth>
                      <InputLabel>Material</InputLabel>
                      <Select
                        label="Material"
                        value={newMatId}
                        onChange={(e) => setNewMatId(e.target.value)}
                      >
                        {materials.map((m) => (
                          <MenuItem key={m.materialId} value={String(m.materialId)}>
                            {m.materialName} ({m.materialMeasure || "unit"})
                          </MenuItem>
                        ))}
                      </Select>
                    </FormControl>
                    <TextField
                      label="Qty"
                      type="number"
                      size="small"
                      value={newMatQty}
                      onChange={(e) => setNewMatQty(e.target.value)}
                      inputProps={{ min: 0.001, step: "0.001" }}
                      sx={{ width: { xs: "100%", sm: 130 } }}
                    />
                    <Button type="submit" variant="contained" startIcon={<AddIcon />}>
                      Set
                    </Button>
                  </Stack>
                </Box>

                <TableContainer>
                  <Table size="small">
                    <TableHead>
                      <TableRow>
                        <TableCell>Material</TableCell>
                        <TableCell align="right">Qty / Unit</TableCell>
                        <TableCell align="right">Unit Price</TableCell>
                        <TableCell>Price Date</TableCell>
                        <TableCell align="right">Line Cost</TableCell>
                        <TableCell align="right">Remove</TableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {breakdown.materials.length === 0 ? (
                        <TableRow>
                          <TableCell colSpan={6} align="center">
                            No materials assigned to this product yet.
                          </TableCell>
                        </TableRow>
                      ) : (
                        breakdown.materials.map((m) => (
                          <TableRow key={m.materialId} hover>
                            <TableCell>{m.materialName}</TableCell>
                            <TableCell align="right">
                              {Number(m.bomQty).toFixed(3)} {m.materialMeasure || ""}
                            </TableCell>
                            <TableCell align="right">{formatCurrency(m.unitPrice)}</TableCell>
                            <TableCell>{formatDateShort(m.effectivePriceDate)}</TableCell>
                            <TableCell align="right">{formatCurrency(m.lineMaterialCost)}</TableCell>
                            <TableCell align="right">
                              <IconButton
                                size="small"
                                color="error"
                                onClick={() => handleDeleteBomItem(m.materialId)}
                              >
                                <DeleteIcon fontSize="small" />
                              </IconButton>
                            </TableCell>
                          </TableRow>
                        ))
                      )}
                    </TableBody>
                  </Table>
                </TableContainer>
              </Paper>

              <Paper sx={{ p: 2.5 }}>
                <Typography variant="h6" sx={{ mb: 2 }}>
                  Other Fixed Expenses (per Batch)
                </Typography>

                <Box component="form" onSubmit={handleUpsertExpense} sx={{ mb: 2 }}>
                  <Stack direction={{ xs: "column", sm: "row" }} spacing={1.5}>
                    <FormControl size="small" fullWidth>
                      <InputLabel>Expense</InputLabel>
                      <Select
                        label="Expense"
                        value={newExpId}
                        onChange={(e) => setNewExpId(e.target.value)}
                      >
                        {expensesCatalog.map((ex) => (
                          <MenuItem key={ex.expenseId} value={String(ex.expenseId)}>
                            {ex.expenseName}
                          </MenuItem>
                        ))}
                      </Select>
                    </FormControl>
                    <TextField
                      label="Value ($)"
                      type="number"
                      size="small"
                      value={newExpValue}
                      onChange={(e) => setNewExpValue(e.target.value)}
                      inputProps={{ min: 0.01, step: "0.01" }}
                      sx={{ width: { xs: "100%", sm: 130 } }}
                    />
                    <Button type="submit" variant="contained" startIcon={<AddIcon />}>
                      Set
                    </Button>
                  </Stack>
                </Box>

                <TableContainer>
                  <Table size="small">
                    <TableHead>
                      <TableRow>
                        <TableCell>Expense Name</TableCell>
                        <TableCell align="right">Value</TableCell>
                        <TableCell align="right">Remove</TableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {breakdown.expenses.length === 0 ? (
                        <TableRow>
                          <TableCell colSpan={3} align="center">
                            No overhead expenses assigned.
                          </TableCell>
                        </TableRow>
                      ) : (
                        breakdown.expenses.map((ex) => (
                          <TableRow key={ex.expenseId} hover>
                            <TableCell>{ex.expenseName}</TableCell>
                            <TableCell align="right">{formatCurrency(ex.expenseValue)}</TableCell>
                            <TableCell align="right">
                              <IconButton
                                size="small"
                                color="error"
                                onClick={() => handleDeleteExpense(ex.expenseId)}
                              >
                                <DeleteIcon fontSize="small" />
                              </IconButton>
                            </TableCell>
                          </TableRow>
                        ))
                      )}
                    </TableBody>
                  </Table>
                </TableContainer>
              </Paper>
            </Stack>
          </Grid>
        </Grid>
      )}
    </Box>
  );
}

export default CalculatorPage;
