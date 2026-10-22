import { createContext } from "react";
import type { Colors } from "../useTheme";

type ThemeContextValue = {
  colorTheme: Colors;
  setColorTheme: React.Dispatch<React.SetStateAction<Colors>>;
};

export const ThemeContext = createContext<ThemeContextValue | null>(null);
