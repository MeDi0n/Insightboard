import { useQuery } from "@tanstack/react-query";
import z from "zod";
import { dashboardKeys } from "../api/dashboardKeys";
import api from "../api/httpClient";
import { DashboardListItemSchema } from "../models/DashboardListItem";
import { DashboardStatus } from "../models/DashboardModel";

export function useGetDashboardList() {
  return useQuery({
    queryKey: dashboardKeys.list,
    queryFn: async () => {
      const res = await api.get(`/dashboards`);
      return z.array(DashboardListItemSchema).parse(res.data);
    },
    refetchInterval: (query) => {
      const dashboards = query.state.data;

      const result = dashboards?.some(
        (dashboard) => dashboard.status === DashboardStatus.Processing,
      )
        ? 1000
        : false;

      return result;
    },
  });
}
