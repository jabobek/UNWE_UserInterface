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
import { api } from "../api/client";
import { useAuth } from "../context/AuthContext";

function ExpensesPage() {
  const { isAdmin } = useAuth();
  const [expenses, setExpenses] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editing, setEditing] = useState(null);
  const [expenseName, setExpenseName] = useState("");

  const loadExpenses = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      const data = await api.get("/catalog/expenses");
      setExpenses(Array.isArray(data) ? data : []);
    } catch (err) {
      setError(err.message || "Failed to load expenses.");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadExpenses();
  }, [loadExpenses]);

  const openCreate = () => {
    setEditing(null);
    setExpenseName("");
    setDialogOpen(true);
  };

  const openEdit = (item) => {
    setEditing(item);
    setExpenseName(item.expenseName);
    setDialogOpen(true);
  };

  const handleSave = async (e) => {
    e.preventDefault();
    setError("");
    try {
      if (editing) {
        await api.put(`/catalog/expenses/${editing.expenseId}`, {
          expenseName: expenseName.trim(),
        });
      } else {
        await api.post("/catalog/expenses", {
          expenseName: expenseName.trim(),
        });
      }
      setDialogOpen(false);
      await loadExpenses();
    } catch (err) {
      setError(err.message || "Failed to save expense type.");
    }
  };

  const handleDelete = async (item) => {
    setError("");
    try {
      await api.delete(`/catalog/expenses/${item.expenseId}`);
      await loadExpenses();
    } catch (err) {
      setError(err.message || "Failed to delete expense type.");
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
          <Typography variant="h4">Expense Types</Typography>
          <Typography variant="body2" color="text.secondary">
            Configure overhead and manufacturing expense categories (labor, energy, shipping, setup)
          </Typography>
        </Box>
        {isAdmin && (
          <Button variant="contained" startIcon={<AddIcon />} onClick={openCreate}>
            Add Expense Type
          </Button>
        )}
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
        <TableContainer component={Paper}>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>ID</TableCell>
                <TableCell>Expense Name</TableCell>
                <TableCell>Usage</TableCell>
                {isAdmin && <TableCell align="right">Actions</TableCell>}
              </TableRow>
            </TableHead>
            <TableBody>
              {expenses.map((item) => (
                <TableRow key={item.expenseId} hover>
                  <TableCell>#{item.expenseId}</TableCell>
                  <TableCell fontWeight={600}>{item.expenseName}</TableCell>
                  <TableCell>
                    <Chip
                      size="small"
                      label={item.isUsedInOtherExpenses ? "Used in Products" : "Unused"}
                      color={item.isUsedInOtherExpenses ? "primary" : "default"}
                      variant="outlined"
                    />
                  </TableCell>
                  {isAdmin && (
                    <TableCell align="right">
                      <IconButton size="small" onClick={() => openEdit(item)}>
                        <EditIcon fontSize="small" />
                      </IconButton>
                      <Tooltip
                        title={
                          item.isUsedInOtherExpenses
                            ? "Cannot delete an expense used by a product"
                            : "Delete expense"
                        }
                      >
                        <span>
                          <IconButton
                            size="small"
                            color="error"
                            disabled={item.isUsedInOtherExpenses}
                            onClick={() => handleDelete(item)}
                          >
                            <DeleteIcon fontSize="small" />
                          </IconButton>
                        </span>
                      </Tooltip>
                    </TableCell>
                  )}
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      )}

      <Dialog open={dialogOpen} onClose={() => setDialogOpen(false)} fullWidth maxWidth="xs">
        <Box component="form" onSubmit={handleSave}>
          <DialogTitle>{editing ? "Edit Expense Type" : "Add Expense Type"}</DialogTitle>
          <DialogContent>
            <TextField
              label="Expense Name"
              value={expenseName}
              onChange={(e) => setExpenseName(e.target.value)}
              required
              fullWidth
              size="small"
              inputProps={{ maxLength: 20 }}
              sx={{ mt: 1 }}
            />
          </DialogContent>
          <DialogActions>
            <Button onClick={() => setDialogOpen(false)}>Cancel</Button>
            <Button type="submit" variant="contained">
              Save
            </Button>
          </DialogActions>
        </Box>
      </Dialog>
    </Box>
  );
}

export default ExpensesPage;
