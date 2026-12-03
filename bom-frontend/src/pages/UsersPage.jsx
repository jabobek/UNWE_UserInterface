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
  FormControl,
  FormControlLabel,
  IconButton,
  InputLabel,
  LinearProgress,
  MenuItem,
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
  Typography,
} from "@mui/material";
import AddIcon from "@mui/icons-material/Add";
import EditIcon from "@mui/icons-material/Edit";
import DeleteIcon from "@mui/icons-material/Delete";
import { api } from "../api/client";
import { useAuth } from "../context/AuthContext";
import { formatBytes, formatDateShort } from "../utils/formatters";
import texts from "../locales/texts.json";

function UsersPage() {
  const { user: currentUser } = useAuth();
  const [users, setUsers] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editing, setEditing] = useState(null);
  const [form, setForm] = useState({
    email: "",
    password: "",
    firstName: "",
    lastName: "",
    role: "User",
    storageQuotaMb: "1024",
    isActive: true,
  });

  const loadUsers = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      const data = await api.get("/auth/users");
      setUsers(Array.isArray(data) ? data : []);
    } catch (err) {
      setError(err.message || "Failed to load users.");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadUsers();
  }, [loadUsers]);

  const openCreate = () => {
    setEditing(null);
    setForm({
      email: "",
      password: "",
      firstName: "",
      lastName: "",
      role: "User",
      storageQuotaMb: "1024",
      isActive: true,
    });
    setDialogOpen(true);
  };

  const openEdit = (u) => {
    setEditing(u);
    setForm({
      email: u.email,
      password: "",
      firstName: u.firstName,
      lastName: u.lastName,
      role: u.role,
      storageQuotaMb: String(Math.round((u.storageQuotaBytes || 1073741824) / (1024 * 1024))),
      isActive: u.isActive,
    });
    setDialogOpen(true);
  };

  const handleSave = async (e) => {
    e.preventDefault();
    setError("");
    const quotaBytes = Math.max(1, Number(form.storageQuotaMb) || 1024) * 1024 * 1024;
    try {
      if (editing) {
        await api.put(`/auth/users/${editing.userId}`, {
          firstName: form.firstName.trim(),
          lastName: form.lastName.trim(),
          role: form.role,
          storageQuotaBytes: quotaBytes,
          isActive: form.isActive,
        });
      } else {
        await api.post("/auth/users", {
          email: form.email.trim(),
          password: form.password,
          firstName: form.firstName.trim(),
          lastName: form.lastName.trim(),
          role: form.role,
          storageQuotaBytes: quotaBytes,
          isActive: form.isActive,
        });
      }
      setDialogOpen(false);
      await loadUsers();
    } catch (err) {
      setError(err.message || "Failed to save user.");
    }
  };

  const handleDelete = async (u) => {
    setError("");
    try {
      await api.delete(`/auth/users/${u.userId}`);
      await loadUsers();
    } catch (err) {
      setError(err.message || "Failed to delete user.");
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
          <Typography variant="h4">{texts.users.title}</Typography>
        </Box>
        <Button variant="contained" startIcon={<AddIcon />} onClick={openCreate}>
          {texts.users.createUser}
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
        <TableContainer component={Paper}>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>User</TableCell>
                <TableCell>Role</TableCell>
                <TableCell>Status</TableCell>
                <TableCell sx={{ minWidth: 180 }}>Storage Quota</TableCell>
                <TableCell>Created</TableCell>
                <TableCell align="right">Actions</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {users.map((u) => {
                const pct =
                  u.storageQuotaBytes > 0
                    ? Math.min(100, Math.round((u.usedStorageBytes / u.storageQuotaBytes) * 100))
                    : 0;
                const isSelf = currentUser?.userId === u.userId;

                return (
                  <TableRow key={u.userId} hover>
                    <TableCell>
                      <Typography variant="body2" fontWeight={600}>
                        {u.firstName} {u.lastName}
                      </Typography>
                      <Typography variant="caption" color="text.secondary">
                        {u.email}
                      </Typography>
                    </TableCell>
                    <TableCell>
                      <Chip
                        size="small"
                        label={u.role}
                        color={u.role === "Administrator" ? "secondary" : "default"}
                      />
                    </TableCell>
                    <TableCell>
                      <Chip
                        size="small"
                        label={u.isActive ? "Active" : "Inactive"}
                        color={u.isActive ? "success" : "default"}
                        variant="outlined"
                      />
                    </TableCell>
                    <TableCell>
                      <Typography variant="caption" display="block">
                        {formatBytes(u.usedStorageBytes)} / {formatBytes(u.storageQuotaBytes)}
                      </Typography>
                      <LinearProgress
                        variant="determinate"
                        value={pct}
                        sx={{ height: 5, borderRadius: 0, mt: 0.5 }}
                      />
                    </TableCell>
                    <TableCell>{formatDateShort(u.createdAt)}</TableCell>
                    <TableCell align="right">
                      <IconButton size="small" onClick={() => openEdit(u)}>
                        <EditIcon fontSize="small" />
                      </IconButton>
                      <IconButton
                        size="small"
                        color="error"
                        disabled={isSelf}
                        onClick={() => handleDelete(u)}
                      >
                        <DeleteIcon fontSize="small" />
                      </IconButton>
                    </TableCell>
                  </TableRow>
                );
              })}
            </TableBody>
          </Table>
        </TableContainer>
      )}

      <Dialog open={dialogOpen} onClose={() => setDialogOpen(false)} fullWidth maxWidth="xs">
        <Box component="form" onSubmit={handleSave}>
          <DialogTitle>{editing ? "Edit User" : "Create User"}</DialogTitle>
          <DialogContent>
            <Stack spacing={2} sx={{ mt: 1 }}>
              {!editing && (
                <>
                  <TextField
                    label="Email"
                    type="email"
                    value={form.email}
                    onChange={(e) => setForm((p) => ({ ...p, email: e.target.value }))}
                    required
                    fullWidth
                    size="small"
                  />
                  <TextField
                    label="Password"
                    type="password"
                    value={form.password}
                    onChange={(e) => setForm((p) => ({ ...p, password: e.target.value }))}
                    required
                    fullWidth
                    size="small"
                    inputProps={{ minLength: 8 }}
                  />
                </>
              )}

              <Stack direction="row" spacing={2}>
                <TextField
                  label="First Name"
                  value={form.firstName}
                  onChange={(e) => setForm((p) => ({ ...p, firstName: e.target.value }))}
                  required
                  fullWidth
                  size="small"
                />
                <TextField
                  label="Last Name"
                  value={form.lastName}
                  onChange={(e) => setForm((p) => ({ ...p, lastName: e.target.value }))}
                  required
                  fullWidth
                  size="small"
                />
              </Stack>

              <Stack direction="row" spacing={2}>
                <FormControl fullWidth size="small">
                  <InputLabel>Role</InputLabel>
                  <Select
                    label="Role"
                    value={form.role}
                    onChange={(e) => setForm((p) => ({ ...p, role: e.target.value }))}
                  >
                    <MenuItem value="User">User</MenuItem>
                    <MenuItem value="Administrator">Administrator</MenuItem>
                  </Select>
                </FormControl>

                <TextField
                  label="Quota (MB)"
                  type="number"
                  value={form.storageQuotaMb}
                  onChange={(e) => setForm((p) => ({ ...p, storageQuotaMb: e.target.value }))}
                  required
                  fullWidth
                  size="small"
                  inputProps={{ min: 1 }}
                />
              </Stack>

              <FormControlLabel
                control={
                  <Switch
                    checked={form.isActive}
                    onChange={(e) => setForm((p) => ({ ...p, isActive: e.target.checked }))}
                  />
                }
                label="Account Active"
              />
            </Stack>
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

export default UsersPage;
