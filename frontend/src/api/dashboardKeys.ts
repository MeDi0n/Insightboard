export const dashboardKeys = {
  list: ["dashboards"] as const,
  detail: (id: string) => ["dashboard", id] as const,
};
