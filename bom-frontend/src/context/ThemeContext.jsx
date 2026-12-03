import React, { createContext, useContext, useMemo, useState } from "react";
import { CssBaseline, ThemeProvider, createTheme } from "@mui/material";

const THEME_STORAGE_KEY = "bom_theme_mode";

const ThemeContext = createContext({
  mode: "light",
  toggleTheme: () => {},
});

export function ThemeModeProvider({ children }) {
  const [mode, setMode] = useState(() => {
    const saved = localStorage.getItem(THEME_STORAGE_KEY);
    if (saved === "dark" || saved === "light") {
      return saved;
    }
    return window.matchMedia?.("(prefers-color-scheme: dark)")?.matches ? "dark" : "light";
  });

  const toggleTheme = () => {
    setMode((prev) => {
      const next = prev === "light" ? "dark" : "light";
      localStorage.setItem(THEME_STORAGE_KEY, next);
      return next;
    });
  };

  const theme = useMemo(
    () =>
      createTheme({
        palette: {
          mode,
          primary: {
            main: mode === "dark" ? "#38bdf8" : "#0284c7",
          },
          secondary: {
            main: mode === "dark" ? "#2dd4bf" : "#0d9488",
          },
          background: {
            default: mode === "dark" ? "#0b1120" : "#f1f5f9",
            paper: mode === "dark" ? "#111827" : "#ffffff",
          },
        },
        shape: {
          borderRadius: 0,
        },
        typography: {
          fontFamily: "'Inter', 'Segoe UI', Roboto, Helvetica, Arial, sans-serif",
          h4: { fontWeight: 700 },
          h5: { fontWeight: 700 },
          h6: { fontWeight: 600 },
        },
        components: {
          MuiPaper: {
            defaultProps: {
              elevation: 0,
            },
            styleOverrides: {
              root: {
                borderRadius: 0,
                border:
                  mode === "dark"
                    ? "1px solid rgba(148, 163, 184, 0.16)"
                    : "1px solid rgba(15, 23, 42, 0.08)",
              },
            },
          },
          MuiButton: {
            styleOverrides: {
              root: {
                borderRadius: 0,
                textTransform: "none",
                fontWeight: 600,
              },
            },
          },
          MuiIconButton: {
            styleOverrides: {
              root: {
                borderRadius: 0,
              },
            },
          },
          MuiChip: {
            styleOverrides: {
              root: {
                borderRadius: 0,
              },
            },
          },
          MuiOutlinedInput: {
            styleOverrides: {
              root: {
                borderRadius: 0,
              },
            },
          },
          MuiAlert: {
            styleOverrides: {
              root: {
                borderRadius: 0,
              },
            },
          },
          MuiLinearProgress: {
            styleOverrides: {
              root: {
                borderRadius: 0,
              },
            },
          },
        },
      }),
    [mode]
  );

  return (
    <ThemeContext.Provider value={{ mode, toggleTheme }}>
      <ThemeProvider theme={theme}>
        <CssBaseline />
        {children}
      </ThemeProvider>
    </ThemeContext.Provider>
  );
}

export function useThemeMode() {
  return useContext(ThemeContext);
}
