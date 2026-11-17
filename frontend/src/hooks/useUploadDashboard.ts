import { useMutation } from "@tanstack/react-query";
import api from "../api/httpClient";

type UploadDashboardInput = {
  file: File;
  chartCount: number;
};

export function useUploadDashboard() {
  return useMutation({
    mutationFn: async ({ file, chartCount }: UploadDashboardInput) => {
      const formData = new FormData();

      formData.append("file", file);
      formData.append("chartCount", chartCount.toString());

      const res = await api.post<{ id: string }>("/dashboards", formData);
      return res.data;
    },
  });
}
