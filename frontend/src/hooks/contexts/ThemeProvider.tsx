import type { ReactNode } from "react";
import useTheme from "../useTheme";
import { ThemeContext } from "./ThemeContext";

export const ThemeProvider = ({ children }: { children: ReactNode }) => {
  const [colorTheme, setColorTheme] = useTheme();

  return (
    <ThemeContext value={{ colorTheme, setColorTheme }}>
      {children}
    </ThemeContext>
  );
};
