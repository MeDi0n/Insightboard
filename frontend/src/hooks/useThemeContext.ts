import { useContext } from "react";
import { ThemeContext } from "./contexts/ThemeContext";

export const useThemeContext = () => {
  const theme = useContext(ThemeContext);

  if (theme === null) {
    throw new Error("useThemeContext must be used within ThemeProvider");
  }

  return theme;
};
