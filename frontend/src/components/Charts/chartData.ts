import type { ValueType } from "recharts/types/component/DefaultTooltipContent";

// Бэкенд отдаёт отсутствующие ячейки пустой строкой, а Recharts превращает её
// в ноль — на графике это читается как настоящий ноль, хотя значения просто нет.

// Меняем пустые строки на null: тогда точка не рисуется, а линия рвётся.
export function withGaps(
  data: Record<string, string>[],
  key: string,
): Record<string, string | null>[] {
  return data.map((row) => ({
    ...row,
    [key]: row[key] === "" || row[key] === undefined ? null : row[key],
  }));
}

export function formatXAxisLabel(value: string) {
  const correctedValue: string = value.trim();
  if (correctedValue === "") {
    return "(no value)";
  } else {
    return value;
  }
}

export function formatYAxisTooltip(value: ValueType | undefined) {
  if (value === null || value === undefined) {
    return "no data";
  } else {
    return value;
  }
}
