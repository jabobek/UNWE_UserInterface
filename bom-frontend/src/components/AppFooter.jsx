import React from "react";
import { Box, Typography } from "@mui/material";

function AppFooter() {
  return (
    <Box
      component="footer"
      sx={{
        py: 2,
        px: 3,
        mt: "auto",
        borderTop: 1,
        borderColor: "divider",
        textAlign: "center",
        bgcolor: "background.paper",
      }}
    >
      <Typography variant="caption" color="text.secondary">
        Bill of Materials
      </Typography>
    </Box>
  );
}

export default AppFooter;
