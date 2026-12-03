import React, { useCallback, useEffect, useRef, useState } from "react";
import * as THREE from "three";
import { OrbitControls } from "three/examples/jsm/controls/OrbitControls.js";
import { STLLoader } from "three/examples/jsm/loaders/STLLoader.js";
import { OBJLoader } from "three/examples/jsm/loaders/OBJLoader.js";
import {
  Alert,
  Box,
  Chip,
  CircularProgress,
  IconButton,
  Paper,
  Stack,
  ToggleButton,
  ToggleButtonGroup,
  Tooltip,
  Typography,
} from "@mui/material";
import CenterFocusStrongIcon from "@mui/icons-material/CenterFocusStrong";
import GridOnIcon from "@mui/icons-material/GridOn";
import CropFreeIcon from "@mui/icons-material/CropFree";
import ViewInArIcon from "@mui/icons-material/ViewInAr";
import { api } from "../api/client";
import { useThemeMode } from "../context/ThemeContext";

const COLOR_SWATCHES = [
  { label: "Steel Blue", hex: "#0284c7" },
  { label: "PLA Orange", hex: "#ea580c" },
  { label: "Emerald", hex: "#059669" },
  { label: "Slate Gray", hex: "#64748b" },
  { label: "Aluminum", hex: "#cbd5e1" },
];

function disposeObject3D(root) {
  if (!root) return;
  root.traverse((child) => {
    if (child.geometry) {
      child.geometry.dispose();
    }
    if (child.material) {
      const mats = Array.isArray(child.material) ? child.material : [child.material];
      mats.forEach((m) => m.dispose());
    }
  });
}

function ModelViewer3D({ file = null, modelUrl = null, fileFormat = "STL", height = 460 }) {
  const { mode } = useThemeMode();
  const mountRef = useRef(null);
  const sceneRef = useRef(null);
  const cameraRef = useRef(null);
  const controlsRef = useRef(null);
  const rendererRef = useRef(null);
  const modelGroupRef = useRef(null);
  const gridRef = useRef(null);
  const axesRef = useRef(null);
  const boxHelperRef = useRef(null);
  const defaultCameraStateRef = useRef({ pos: new THREE.Vector3(120, 90, 120), target: new THREE.Vector3(0, 0, 0) });

  const [wireframe, setWireframe] = useState(false);
  const [showGrid, setShowGrid] = useState(true);
  const [showBox, setShowBox] = useState(false);
  const [modelColor, setModelColor] = useState("#0284c7");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  const [dimensions, setDimensions] = useState(null);

  const resetCamera = useCallback(() => {
    const camera = cameraRef.current;
    const controls = controlsRef.current;
    if (!camera || !controls) return;
    const { pos, target } = defaultCameraStateRef.current;
    camera.position.copy(pos);
    controls.target.copy(target);
    controls.update();
  }, []);

  // Initialize Three.js scene, renderer, lights, and ResizeObserver once
  useEffect(() => {
    const container = mountRef.current;
    if (!container) return;

    const scene = new THREE.Scene();
    sceneRef.current = scene;

    const width = container.clientWidth || 640;
    const h = container.clientHeight || height;
    const camera = new THREE.PerspectiveCamera(45, width / h, 0.1, 10000);
    camera.position.set(120, 90, 120);
    cameraRef.current = camera;

    const renderer = new THREE.WebGLRenderer({ antialias: true });
    renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
    renderer.setSize(width, h);
    container.appendChild(renderer.domElement);
    rendererRef.current = renderer;

    const controls = new OrbitControls(camera, renderer.domElement);
    controls.enableDamping = true;
    controls.dampingFactor = 0.08;
    controlsRef.current = controls;

    const ambient = new THREE.AmbientLight(0xffffff, 0.65);
    const keyLight = new THREE.DirectionalLight(0xffffff, 0.9);
    keyLight.position.set(1, 1.5, 1).normalize();
    const fillLight = new THREE.DirectionalLight(0xffffff, 0.45);
    fillLight.position.set(-1, -0.5, -1).normalize();
    scene.add(ambient, keyLight, fillLight);

    const axes = new THREE.AxesHelper(40);
    axesRef.current = axes;
    scene.add(axes);

    let animId = 0;
    const animate = () => {
      animId = requestAnimationFrame(animate);
      controls.update();
      renderer.render(scene, camera);
    };
    animate();

    const resizeObserver = new ResizeObserver((entries) => {
      for (const entry of entries) {
        const w = entry.contentRect.width;
        const ch = entry.contentRect.height;
        if (w > 0 && ch > 0) {
          camera.aspect = w / ch;
          camera.updateProjectionMatrix();
          renderer.setSize(w, ch);
        }
      }
    });
    resizeObserver.observe(container);

    return () => {
      cancelAnimationFrame(animId);
      resizeObserver.disconnect();
      controls.dispose();
      if (modelGroupRef.current) {
        disposeObject3D(modelGroupRef.current);
      }
      renderer.dispose();
      if (renderer.domElement.parentNode === container) {
        container.removeChild(renderer.domElement);
      }
    };
  }, [height]);

  // Adapt scene background and grid to Dark/Light mode
  useEffect(() => {
    const scene = sceneRef.current;
    if (!scene) return;

    const isDark = mode === "dark";
    scene.background = new THREE.Color(isDark ? "#0f172a" : "#e2e8f0");

    if (gridRef.current) {
      scene.remove(gridRef.current);
      gridRef.current.geometry.dispose();
      gridRef.current.material.dispose();
    }

    const grid = new THREE.GridHelper(
      200,
      20,
      isDark ? 0x38bdf8 : 0x64748b,
      isDark ? 0x1e293b : 0xcbd5e1
    );
    grid.visible = showGrid;
    gridRef.current = grid;
    scene.add(grid);

    if (axesRef.current) {
      axesRef.current.visible = showGrid;
    }
  }, [mode, showGrid]);

  // Update wireframe and color on loaded mesh materials
  useEffect(() => {
    if (!modelGroupRef.current) return;
    modelGroupRef.current.traverse((child) => {
      if (child.isMesh && child.material) {
        child.material.color.set(modelColor);
        child.material.wireframe = wireframe;
        child.material.needsUpdate = true;
      }
    });
  }, [wireframe, modelColor]);

  // Toggle bounding box helper visibility
  useEffect(() => {
    if (boxHelperRef.current) {
      boxHelperRef.current.visible = showBox;
    }
  }, [showBox]);

  // Load 3D geometry from local File or authenticated API URL
  useEffect(() => {
    const scene = sceneRef.current;
    const camera = cameraRef.current;
    const controls = controlsRef.current;
    if (!scene || !camera || !controls) return;
    if (!file && !modelUrl) return;

    const abortController = new AbortController();
    let active = true;

    async function loadModel() {
      setLoading(true);
      setError("");
      setDimensions(null);

      try {
        const format = (fileFormat || (file?.name?.endsWith(".obj") ? "OBJ" : "STL")).toUpperCase();
        const buffer = file
          ? await file.arrayBuffer()
          : await api.get(modelUrl, {
              responseType: "arrayBuffer",
              signal: abortController.signal,
            });

        if (!active) return;

        let loadedRoot;
        const material = new THREE.MeshStandardMaterial({
          color: modelColor,
          roughness: 0.45,
          metalness: 0.15,
          wireframe,
          side: THREE.DoubleSide,
        });

        if (format === "STL") {
          const geometry = new STLLoader().parse(buffer);
          geometry.computeVertexNormals();
          const mesh = new THREE.Mesh(geometry, material);
          const group = new THREE.Group();
          group.add(mesh);
          loadedRoot = group;
        } else if (format === "OBJ") {
          const text = new TextDecoder().decode(buffer);
          const obj = new OBJLoader().parse(text);
          obj.traverse((child) => {
            if (child.isMesh) {
              if (!child.geometry.attributes.normal) {
                child.geometry.computeVertexNormals();
              }
              child.material = material.clone();
            }
          });
          material.dispose();
          loadedRoot = obj;
        } else {
          throw new Error(`Unsupported format: ${format}`);
        }

        // Remove previous model and box helper
        if (modelGroupRef.current) {
          scene.remove(modelGroupRef.current);
          disposeObject3D(modelGroupRef.current);
        }
        if (boxHelperRef.current) {
          scene.remove(boxHelperRef.current);
          boxHelperRef.current.dispose();
        }

        // Center model on X/Z and place bottom on Y=0 grid plane
        const rawBox = new THREE.Box3().setFromObject(loadedRoot);
        const size = new THREE.Vector3();
        const center = new THREE.Vector3();
        rawBox.getSize(size);
        rawBox.getCenter(center);

        loadedRoot.position.x -= center.x;
        loadedRoot.position.z -= center.z;
        loadedRoot.position.y -= rawBox.min.y;

        scene.add(loadedRoot);
        modelGroupRef.current = loadedRoot;

        const boxHelper = new THREE.BoxHelper(loadedRoot, 0xf59e0b);
        boxHelper.visible = showBox;
        scene.add(boxHelper);
        boxHelperRef.current = boxHelper;

        setDimensions({
          x: size.x,
          y: size.y,
          z: size.z,
        });

        const maxDim = Math.max(size.x, size.y, size.z, 10);
        const dist = maxDim * 1.8;
        const target = new THREE.Vector3(0, size.y / 2, 0);
        const camPos = new THREE.Vector3(dist * 0.75, dist * 0.65 + size.y / 2, dist * 0.75);

        camera.near = Math.max(0.01, maxDim / 1000);
        camera.far = Math.max(10000, maxDim * 50);
        camera.updateProjectionMatrix();

        defaultCameraStateRef.current = { pos: camPos.clone(), target: target.clone() };
        camera.position.copy(camPos);
        controls.target.copy(target);
        controls.update();
      } catch (err) {
        if (!abortController.signal.aborted && active) {
          setError(err?.message || "Failed to load 3D model.");
        }
      } finally {
        if (active) {
          setLoading(false);
        }
      }
    }

    loadModel();

    return () => {
      active = false;
      abortController.abort();
    };
  }, [file, modelUrl, fileFormat]);

  return (
    <Paper sx={{ overflow: "hidden", display: "flex", flexDirection: "column" }}>
      <Box
        sx={{
          px: 1.5,
          py: 1,
          borderBottom: 1,
          borderColor: "divider",
          display: "flex",
          flexWrap: "wrap",
          alignItems: "center",
          justifyContent: "space-between",
          gap: 1,
        }}
      >
        <Stack direction="row" spacing={1} alignItems="center" flexWrap="wrap">
          <ToggleButtonGroup
            size="small"
            exclusive
            value={wireframe ? "wireframe" : "solid"}
            onChange={(_, val) => {
              if (val !== null) setWireframe(val === "wireframe");
            }}
          >
            <ToggleButton value="solid">Solid</ToggleButton>
            <ToggleButton value="wireframe">Wireframe</ToggleButton>
          </ToggleButtonGroup>

          <Tooltip title="Toggle grid and axes">
            <ToggleButton
              size="small"
              value="grid"
              selected={showGrid}
              onChange={() => setShowGrid((prev) => !prev)}
            >
              <GridOnIcon fontSize="small" />
            </ToggleButton>
          </Tooltip>

          <Tooltip title="Toggle bounding box">
            <ToggleButton
              size="small"
              value="box"
              selected={showBox}
              onChange={() => setShowBox((prev) => !prev)}
            >
              <CropFreeIcon fontSize="small" />
            </ToggleButton>
          </Tooltip>

          <Tooltip title="Reset camera view">
            <IconButton size="small" onClick={resetCamera} aria-label="Reset camera view">
              <CenterFocusStrongIcon fontSize="small" />
            </IconButton>
          </Tooltip>
        </Stack>

        <Stack direction="row" spacing={0.75} alignItems="center">
          {dimensions && (
            <Chip
              size="small"
              icon={<ViewInArIcon />}
              label={`${dimensions.x.toFixed(1)} x ${dimensions.y.toFixed(1)} x ${dimensions.z.toFixed(1)}`}
              variant="outlined"
            />
          )}

          {COLOR_SWATCHES.map((swatch) => (
            <Tooltip key={swatch.hex} title={swatch.label}>
              <Box
                onClick={() => setModelColor(swatch.hex)}
                sx={{
                  width: 18,
                  height: 18,
                  borderRadius: 0,
                  bgcolor: swatch.hex,
                  cursor: "pointer",
                  border: modelColor === swatch.hex ? "2px solid" : "1px solid",
                  borderColor: modelColor === swatch.hex ? "text.primary" : "divider",
                }}
              />
            </Tooltip>
          ))}
        </Stack>
      </Box>

      <Box sx={{ position: "relative", width: "100%", height }}>
        <Box ref={mountRef} sx={{ width: "100%", height: "100%" }} />

        {loading && (
          <Box
            sx={{
              position: "absolute",
              inset: 0,
              display: "flex",
              flexDirection: "column",
              alignItems: "center",
              justifyContent: "center",
              bgcolor: "rgba(15, 23, 42, 0.35)",
              gap: 1,
            }}
          >
            <CircularProgress size={32} />
            <Typography variant="caption" color="common.white">
              Loading 3D geometry...
            </Typography>
          </Box>
        )}

        {error && (
          <Box sx={{ position: "absolute", top: 12, left: 12, right: 12 }}>
            <Alert severity="error">{error}</Alert>
          </Box>
        )}
      </Box>
    </Paper>
  );
}

export default ModelViewer3D;
