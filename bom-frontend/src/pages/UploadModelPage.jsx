import React, { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import {
  Alert,
  Box,
  Button,
  FormControl,
  FormControlLabel,
  Grid,
  InputLabel,
  LinearProgress,
  MenuItem,
  Paper,
  Select,
  Stack,
  Switch,
  TextField,
  Typography,
} from "@mui/material";
import CloudUploadIcon from "@mui/icons-material/CloudUpload";
import { api } from "../api/client";
import { useAuth } from "../context/AuthContext";
import ModelViewer3D from "../components/ModelViewer3D";
import { formatBytes } from "../utils/formatters";
import texts from "../locales/texts.json";

function UploadModelPage() {
  const { quota, refreshQuota } = useAuth();
  const navigate = useNavigate();

  const [file, setFile] = useState(null);
  const [name, setName] = useState("");
  const [description, setDescription] = useState("");
  const [category, setCategory] = useState("");
  const [unit, setUnit] = useState("mm");
  const [isPublic, setIsPublic] = useState(false);
  const [defaultMaterialId, setDefaultMaterialId] = useState("");
  const [materials, setMaterials] = useState([]);
  const [dragActive, setDragActive] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState("");

  useEffect(() => {
    refreshQuota();
    api
      .get("/catalog/materials")
      .then((data) => setMaterials(Array.isArray(data) ? data : []))
      .catch(() => {});
  }, [refreshQuota]);

  const usedBytes = quota?.usedBytes ?? 0;
  const quotaBytes = quota?.quotaBytes ?? 1073741824;
  const remainingBytes = Math.max(0, quotaBytes - usedBytes);
  const exceedsQuota = file ? file.size > remainingBytes : false;

  const handleSelectedFile = (selected) => {
    setError("");
    if (!selected) return;
    const lower = selected.name.toLowerCase();
    if (!lower.endsWith(".stl") && !lower.endsWith(".obj")) {
      setError("Unsupported file format. Please choose an .stl or .obj file.");
      return;
    }
    setFile(selected);
    if (!name.trim()) {
      const baseName = selected.name.replace(/\.(stl|obj)$/i, "");
      setName(baseName.slice(0, 150));
    }
  };

  const handleDrop = (e) => {
    e.preventDefault();
    setDragActive(false);
    const dropped = e.dataTransfer?.files?.[0];
    if (dropped) handleSelectedFile(dropped);
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError("");
    if (!file) {
      setError("Please select an STL or OBJ file.");
      return;
    }
    if (exceedsQuota) {
      setError("File exceeds your remaining 1 GB storage quota.");
      return;
    }

    const formData = new FormData();
    formData.append("file", file);
    formData.append("name", name.trim());
    if (description.trim()) formData.append("description", description.trim());
    if (category.trim()) formData.append("category", category.trim());
    formData.append("unit", unit);
    formData.append("isPublic", String(isPublic));
    if (defaultMaterialId) formData.append("defaultMaterialId", String(defaultMaterialId));

    setSubmitting(true);
    try {
      const created = await api.post("/models/upload", formData);
      await refreshQuota();
      navigate(`/models/${created.modelId}`);
    } catch (err) {
      setError(err.message || "Failed to upload 3D model.");
    } finally {
      setSubmitting(false);
    }
  };

  const detectedFormat = file?.name?.toLowerCase().endsWith(".obj") ? "OBJ" : "STL";
  const quotaPercent = quotaBytes > 0 ? Math.min(100, Math.round((usedBytes / quotaBytes) * 100)) : 0;

  return (
    <Box>
      <Typography variant="h4" sx={{ mb: 3 }}>
        {texts.upload.title}
      </Typography>

      <Grid container spacing={3}>
        <Grid item xs={12} lg={5}>
          <Paper sx={{ p: 3 }}>
            <Box sx={{ mb: 2.5 }}>
              <Stack direction="row" justifyContent="space-between" sx={{ mb: 0.5 }}>
                <Typography variant="caption" color="text.secondary">
                  Remaining Quota
                </Typography>
                <Typography variant="caption" fontWeight={600}>
                  {formatBytes(remainingBytes)} free of {formatBytes(quotaBytes)}
                </Typography>
              </Stack>
              <LinearProgress
                variant="determinate"
                value={quotaPercent}
                color={exceedsQuota || quotaPercent > 90 ? "error" : "primary"}
                sx={{ height: 6, borderRadius: 0 }}
              />
            </Box>

            <Box
              onDragOver={(e) => {
                e.preventDefault();
                setDragActive(true);
              }}
              onDragLeave={() => setDragActive(false)}
              onDrop={handleDrop}
              sx={{
                border: "2px dashed",
                borderColor: dragActive ? "primary.main" : "divider",
                borderRadius: 0,
                p: 3,
                textAlign: "center",
                mb: 2.5,
                bgcolor: dragActive ? "action.hover" : "transparent",
              }}
            >
              <CloudUploadIcon color="primary" sx={{ fontSize: 36, mb: 1 }} />
              <Typography variant="body2" fontWeight={600}>
                {file ? file.name : "Drag and drop .stl or .obj file here"}
              </Typography>
              <Typography variant="caption" color="text.secondary" display="block" sx={{ mb: 1.5 }}>
                {file ? `${formatBytes(file.size)} (${detectedFormat})` : "Max single file: 100 MB"}
              </Typography>
              <Button variant="outlined" component="label" size="small">
                Choose File
                <input
                  type="file"
                  hidden
                  accept=".stl,.obj"
                  onChange={(e) => handleSelectedFile(e.target.files?.[0])}
                />
              </Button>
            </Box>

            {exceedsQuota && (
              <Alert severity="error" sx={{ mb: 2 }}>
                This file ({formatBytes(file.size)}) exceeds your remaining quota ({formatBytes(remainingBytes)}).
              </Alert>
            )}

            {error && (
              <Alert severity="error" sx={{ mb: 2 }}>
                {error}
              </Alert>
            )}

            <Box component="form" onSubmit={handleSubmit}>
              <Stack spacing={2}>
                <TextField
                  label="Model Name"
                  value={name}
                  onChange={(e) => setName(e.target.value)}
                  required
                  fullWidth
                  size="small"
                  inputProps={{ maxLength: 150 }}
                />

                <TextField
                  label="Description"
                  value={description}
                  onChange={(e) => setDescription(e.target.value)}
                  fullWidth
                  multiline
                  rows={2}
                  size="small"
                  inputProps={{ maxLength: 1000 }}
                />

                <Stack direction={{ xs: "column", sm: "row" }} spacing={2}>
                  <TextField
                    label="Category"
                    value={category}
                    onChange={(e) => setCategory(e.target.value)}
                    fullWidth
                    size="small"
                    placeholder="e.g. Brackets, Enclosures"
                    inputProps={{ maxLength: 100 }}
                  />
                  <FormControl fullWidth size="small">
                    <InputLabel>File Unit</InputLabel>
                    <Select label="File Unit" value={unit} onChange={(e) => setUnit(e.target.value)}>
                      <MenuItem value="mm">Millimeters (mm)</MenuItem>
                      <MenuItem value="cm">Centimeters (cm)</MenuItem>
                      <MenuItem value="m">Meters (m)</MenuItem>
                    </Select>
                  </FormControl>
                </Stack>

                <FormControl fullWidth size="small">
                  <InputLabel>Default Material (optional)</InputLabel>
                  <Select
                    label="Default Material (optional)"
                    value={defaultMaterialId}
                    onChange={(e) => setDefaultMaterialId(e.target.value)}
                  >
                    <MenuItem value="">None</MenuItem>
                    {materials.map((m) => (
                      <MenuItem key={m.materialId} value={m.materialId}>
                        {m.materialName} ({m.materialDensity ?? "-"} g/cm3)
                      </MenuItem>
                    ))}
                  </Select>
                </FormControl>

                <FormControlLabel
                  control={
                    <Switch checked={isPublic} onChange={(e) => setIsPublic(e.target.checked)} />
                  }
                  label={isPublic ? "Public in Internal Library" : "Private (only visible to you)"}
                />

                <Button
                  type="submit"
                  variant="contained"
                  disabled={!file || exceedsQuota || submitting}
                  startIcon={<CloudUploadIcon />}
                >
                  {submitting ? texts.upload.uploading : texts.upload.submit}
                </Button>
              </Stack>
            </Box>
          </Paper>
        </Grid>

        <Grid item xs={12} lg={7}>
          {file ? (
            <ModelViewer3D file={file} fileFormat={detectedFormat} height={540} />
          ) : (
            <Paper
              sx={{
                height: 540,
                display: "flex",
                alignItems: "center",
                justifyContent: "center",
                p: 3,
                textAlign: "center",
              }}
            >
              <Typography color="text.secondary">
                {texts.upload.previewPlaceholder}
              </Typography>
            </Paper>
          )}
        </Grid>
      </Grid>
    </Box>
  );
}

export default UploadModelPage;
