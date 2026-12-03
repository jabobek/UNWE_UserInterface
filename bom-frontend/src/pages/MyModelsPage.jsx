import React, { useCallback, useEffect, useState } from "react";
import { Link } from "react-router-dom";
import {
  Alert,
  Box,
  Button,
  Chip,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogContentText,
  DialogTitle,
  IconButton,
  LinearProgress,
  Paper,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Tooltip,
  Typography,
} from "@mui/material";
import CloudUploadIcon from "@mui/icons-material/CloudUpload";
import VisibilityIcon from "@mui/icons-material/Visibility";
import DeleteIcon from "@mui/icons-material/Delete";
import PlaylistRemoveIcon from "@mui/icons-material/PlaylistRemove";
import PublicIcon from "@mui/icons-material/Public";
import LockIcon from "@mui/icons-material/Lock";
import { api } from "../api/client";
import { useAuth } from "../context/AuthContext";
import { formatBytes, formatDateShort } from "../utils/formatters";
import texts from "../locales/texts.json";

function MyModelsPage() {
  const { quota, refreshQuota } = useAuth();
  const [models, setModels] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [busyId, setBusyId] = useState(null);
  const [deleteTarget, setDeleteTarget] = useState(null);

  const loadModels = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      const [data] = await Promise.all([api.get("/models/my"), refreshQuota()]);
      setModels(Array.isArray(data) ? data : []);
    } catch (err) {
      setError(err.message || "Failed to load your models.");
    } finally {
      setLoading(false);
    }
  }, [refreshQuota]);

  useEffect(() => {
    loadModels();
  }, [loadModels]);

  const handleToggleVisibility = async (model) => {
    setBusyId(model.modelId);
    setError("");
    try {
      const updated = await api.put(`/models/${model.modelId}`, {
        name: model.name,
        description: model.description || null,
        category: model.category || null,
        isPublic: !model.isPublic,
        defaultMaterialId: model.defaultMaterialId || null,
        linkedProductId: model.linkedProductId || null,
      });
      setModels((prev) => prev.map((m) => (m.modelId === model.modelId ? updated : m)));
    } catch (err) {
      setError(err.message || "Failed to update visibility.");
    } finally {
      setBusyId(null);
    }
  };

  const handleRemoveFromList = async (model) => {
    setBusyId(model.modelId);
    setError("");
    try {
      await api.delete(`/models/${model.modelId}/my-list`);
      setModels((prev) => prev.filter((m) => m.modelId !== model.modelId));
    } catch (err) {
      setError(err.message || "Failed to remove model from your list.");
    } finally {
      setBusyId(null);
    }
  };

  const handleConfirmDelete = async () => {
    if (!deleteTarget) return;
    setBusyId(deleteTarget.modelId);
    setError("");
    try {
      await api.delete(`/models/${deleteTarget.modelId}`);
      setModels((prev) => prev.filter((m) => m.modelId !== deleteTarget.modelId));
      await refreshQuota();
      setDeleteTarget(null);
    } catch (err) {
      setError(err.message || "Failed to delete model.");
    } finally {
      setBusyId(null);
    }
  };

  const usedBytes = quota?.usedBytes ?? 0;
  const quotaBytes = quota?.quotaBytes ?? 1073741824;
  const quotaPercent = quotaBytes > 0 ? Math.min(100, Math.round((usedBytes / quotaBytes) * 100)) : 0;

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
          <Typography variant="h4">{texts.myModels.title}</Typography>
        </Box>
        <Button component={Link} to="/models/upload" variant="contained" startIcon={<CloudUploadIcon />}>
          {texts.myModels.uploadModel}
        </Button>
      </Stack>

      <Paper sx={{ p: 2.5, mb: 3 }}>
        <Stack direction={{ xs: "column", sm: "row" }} justifyContent="space-between" spacing={1} sx={{ mb: 1 }}>
          <Typography variant="subtitle2">Personal Storage Quota (1 GB Limit)</Typography>
          <Typography variant="body2" fontWeight={600}>
            {formatBytes(usedBytes)} / {formatBytes(quotaBytes)} ({quotaPercent}%)
          </Typography>
        </Stack>
        <LinearProgress
          variant="determinate"
          value={quotaPercent}
          color={quotaPercent > 90 ? "error" : quotaPercent > 75 ? "warning" : "primary"}
          sx={{ height: 8, borderRadius: 0 }}
        />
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
      ) : models.length === 0 ? (
        <Paper sx={{ p: 4, textAlign: "center" }}>
          <Typography color="text.secondary" sx={{ mb: 2 }}>
            Your model list is empty.
          </Typography>
          <Stack direction="row" spacing={1.5} justifyContent="center">
            <Button component={Link} to="/models/upload" variant="contained">
              Upload Model
            </Button>
            <Button component={Link} to="/models/library" variant="outlined">
              Browse Library
            </Button>
          </Stack>
        </Paper>
      ) : (
        <TableContainer component={Paper}>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>Name</TableCell>
                <TableCell>Format</TableCell>
                <TableCell>Dimensions (mm)</TableCell>
                <TableCell align="right">Volume (cm3)</TableCell>
                <TableCell align="right">Size</TableCell>
                <TableCell>Ownership</TableCell>
                <TableCell>Visibility</TableCell>
                <TableCell>Created</TableCell>
                <TableCell align="right">Actions</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {models.map((model) => (
                <TableRow key={model.modelId} hover>
                  <TableCell>
                    <Typography
                      component={Link}
                      to={`/models/${model.modelId}`}
                      variant="body2"
                      fontWeight={600}
                      sx={{ textDecoration: "none", color: "primary.main" }}
                    >
                      {model.name}
                    </Typography>
                    {model.category && (
                      <Typography variant="caption" color="text.secondary" display="block">
                        {model.category}
                      </Typography>
                    )}
                  </TableCell>
                  <TableCell>
                    <Chip size="small" label={model.fileFormat} variant="outlined" />
                  </TableCell>
                  <TableCell>
                    {Number(model.dimXMm).toFixed(1)} x {Number(model.dimYMm).toFixed(1)} x{" "}
                    {Number(model.dimZMm).toFixed(1)}
                  </TableCell>
                  <TableCell align="right">{Number(model.volumeCm3).toFixed(2)}</TableCell>
                  <TableCell align="right">{formatBytes(model.fileSizeBytes)}</TableCell>
                  <TableCell>
                    <Chip
                      size="small"
                      label={model.isOwner ? "Owner" : "Library"}
                      color={model.isOwner ? "primary" : "default"}
                    />
                  </TableCell>
                  <TableCell>
                    {model.isOwner ? (
                      <Tooltip title="Click to toggle Private / Public visibility">
                        <Chip
                          size="small"
                          icon={model.isPublic ? <PublicIcon /> : <LockIcon />}
                          label={model.isPublic ? "Public" : "Private"}
                          color={model.isPublic ? "success" : "default"}
                          onClick={() => handleToggleVisibility(model)}
                          disabled={busyId === model.modelId}
                          clickable
                        />
                      </Tooltip>
                    ) : (
                      <Chip size="small" icon={<PublicIcon />} label="Public" variant="outlined" />
                    )}
                  </TableCell>
                  <TableCell>{formatDateShort(model.createdAt)}</TableCell>
                  <TableCell align="right">
                    <Stack direction="row" spacing={0.5} justifyContent="flex-end">
                      <Tooltip title="Open 3D viewer and calculator">
                        <IconButton component={Link} to={`/models/${model.modelId}`} size="small">
                          <VisibilityIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                      {!model.isOwner && (
                        <Tooltip title="Remove from My List">
                          <IconButton
                            size="small"
                            onClick={() => handleRemoveFromList(model)}
                            disabled={busyId === model.modelId}
                          >
                            <PlaylistRemoveIcon fontSize="small" />
                          </IconButton>
                        </Tooltip>
                      )}
                      {model.isOwner && (
                        <Tooltip title="Delete model permanently">
                          <IconButton
                            size="small"
                            color="error"
                            onClick={() => setDeleteTarget(model)}
                            disabled={busyId === model.modelId}
                          >
                            <DeleteIcon fontSize="small" />
                          </IconButton>
                        </Tooltip>
                      )}
                    </Stack>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      )}

      <Dialog open={Boolean(deleteTarget)} onClose={() => setDeleteTarget(null)}>
        <DialogTitle>Delete 3D Model</DialogTitle>
        <DialogContent>
          <DialogContentText>
            Are you sure you want to permanently delete &quot;{deleteTarget?.name}&quot;? This frees{" "}
            {formatBytes(deleteTarget?.fileSizeBytes)} from your storage quota and cannot be undone.
          </DialogContentText>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setDeleteTarget(null)}>Cancel</Button>
          <Button onClick={handleConfirmDelete} color="error" variant="contained">
            Delete
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  );
}

export default MyModelsPage;
