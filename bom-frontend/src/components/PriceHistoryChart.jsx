import React, { useMemo } from "react";
import { Box, Typography, useTheme } from "@mui/material";
import { formatCurrency, formatDateShort } from "../utils/formatters";

function PriceHistoryChart({ entries }) {
  const theme = useTheme();

  const sorted = useMemo(() => {
    if (!Array.isArray(entries) || entries.length === 0) return [];
    return [...entries].sort((a, b) => new Date(a.priceDate) - new Date(b.priceDate));
  }, [entries]);

  if (sorted.length === 0) {
    return null;
  }

  const width = 460;
  const height = 180;
  const padLeft = 48;
  const padRight = 16;
  const padTop = 16;
  const padBottom = 28;
  const plotW = width - padLeft - padRight;
  const plotH = height - padTop - padBottom;

  const prices = sorted.map((e) => Number(e.pricePrice));
  const minVal = Math.min(...prices);
  const maxVal = Math.max(...prices);
  const range = maxVal - minVal || Math.max(1, maxVal * 0.2);
  const yMin = Math.max(0, minVal - range * 0.15);
  const yMax = maxVal + range * 0.15;
  const ySpan = yMax - yMin || 1;

  const points = sorted.map((entry, idx) => {
    const x =
      sorted.length === 1
        ? padLeft + plotW / 2
        : padLeft + (idx / (sorted.length - 1)) * plotW;
    const y = padTop + plotH - ((Number(entry.pricePrice) - yMin) / ySpan) * plotH;
    return { x, y, entry };
  });

  const polylinePoints = points.map((p) => `${p.x.toFixed(1)},${p.y.toFixed(1)}`).join(" ");
  const areaPath =
    points.length > 1
      ? `M ${points[0].x.toFixed(1)},${(padTop + plotH).toFixed(1)} ` +
        points.map((p) => `L ${p.x.toFixed(1)},${p.y.toFixed(1)}`).join(" ") +
        ` L ${points[points.length - 1].x.toFixed(1)},${(padTop + plotH).toFixed(1)} Z`
      : "";

  const strokeColor = theme.palette.primary.main;
  const gridColor = theme.palette.divider;
  const textColor = theme.palette.text.secondary;

  const yTicks = [yMin, yMin + ySpan / 2, yMax];

  return (
    <Box sx={{ mb: 2 }}>
      <Box
        component="svg"
        viewBox={`0 0 ${width} ${height}`}
        sx={{ width: "100%", height: "auto", display: "block" }}
      >
        {yTicks.map((tick, i) => {
          const y = padTop + plotH - ((tick - yMin) / ySpan) * plotH;
          return (
            <g key={i}>
              <line
                x1={padLeft}
                y1={y}
                x2={width - padRight}
                y2={y}
                stroke={gridColor}
                strokeDasharray="3 3"
              />
              <text
                x={padLeft - 6}
                y={y + 4}
                textAnchor="end"
                fontSize="10"
                fill={textColor}
              >
                {tick.toFixed(2)}
              </text>
            </g>
          );
        })}

        {areaPath && <path d={areaPath} fill={strokeColor} fillOpacity="0.12" />}

        {points.length > 1 && (
          <polyline
            fill="none"
            stroke={strokeColor}
            strokeWidth="2.5"
            strokeLinejoin="round"
            strokeLinecap="round"
            points={polylinePoints}
          />
        )}

        {points.map((p, idx) => (
          <g key={idx}>
            <circle cx={p.x} cy={p.y} r="4" fill={strokeColor} />
            <title>{`${formatDateShort(p.entry.priceDate)}: ${formatCurrency(p.entry.pricePrice)}`}</title>
            {(idx === 0 || idx === points.length - 1 || points.length <= 6) && (
              <text
                x={p.x}
                y={height - 8}
                textAnchor="middle"
                fontSize="9"
                fill={textColor}
              >
                {formatDateShort(p.entry.priceDate).slice(5)}
              </text>
            )}
          </g>
        ))}
      </Box>
      <Typography variant="caption" color="text.secondary">
        {formatDateShort(sorted[0].priceDate)} - {formatDateShort(sorted[sorted.length - 1].priceDate)}
      </Typography>
    </Box>
  );
}

export default PriceHistoryChart;
