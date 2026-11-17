import { useQueryClient } from "@tanstack/react-query";
import axios from "axios";
import { Upload } from "lucide-react";
import React, { useState } from "react";
import { dashboardKeys } from "../../api/dashboardKeys";
import { useUploadDashboard } from "../../hooks/useUploadDashboard";
import "./UploadForm.css";

type UploadFormProps = {
  onCreated: (id: string) => void;
};

function getUploadErrorMessage(error: Error | null): string | null {
  if (error == null) return null;

  if (axios.isAxiosError(error)) {
    if (error.response) {
      return error.response?.data?.error ?? "Upload failed";
    }

    return "Server is not available right now";
  } else {
    return "Upload failed";
  }
}

const MAX_FILE_SIZE = 5 * 1024 * 1024;

const UploadForm = ({ onCreated }: UploadFormProps) => {
  const [file, setFile] = useState<File | null>(null);
  const [chartCount, setChartCount] = useState<number>(2);
  const { mutate, isPending, error } = useUploadDashboard();
  const errorMessage = getUploadErrorMessage(error);
  const queryClient = useQueryClient();

  const isTooLarge = file !== null && file.size > MAX_FILE_SIZE;

  function handleFileChange(e: React.ChangeEvent<HTMLInputElement>) {
    setFile(e.target.files?.[0] ?? null);
  }

  function handleChartCountChange(e: React.ChangeEvent<HTMLSelectElement>) {
    setChartCount(Number(e.target.value));
  }

  function handleSubmit(e: React.FormEvent) {
    e.preventDefault();

    if (!file) return;

    mutate(
      { file, chartCount },
      {
        onSuccess: (data) => {
          queryClient.invalidateQueries({ queryKey: dashboardKeys.list });
          onCreated(data.id);
        },
      },
    );
  }

  return (
    <div className="page-width">
      <div className="upload-card">
        <h1 className="title">Build a dashboard from your data</h1>
        <p className="subtitle">
          Upload a CSV or Excel file — AI picks the charts and builds the
          dashboard
        </p>
        <form onSubmit={handleSubmit}>
          <label className="dropzone">
            <Upload className="upload-icon" />
            <span>Drag your file here</span>
            <span className="or">or</span>
            <span className="choose">Choose your file</span>
            <input
              type="file"
              accept=".csv,.xlsx,.pdf"
              onChange={handleFileChange}
              hidden
            />
            {file && <span className="filename">{file.name}</span>}
          </label>
          {errorMessage && <span className="upload-error">{errorMessage}</span>}
          {isTooLarge && (
            <span className="upload-error">The file is larger than 5 MB</span>
          )}

          <select value={chartCount} onChange={handleChartCountChange}>
            <option value={1} label="Charts 1"></option>
            <option value={2} label="Charts 2"></option>
            <option value={3} label="Charts 3"></option>
            <option value={4} label="Charts 4"></option>
            <option value={5} label="Charts 5"></option>
            <option value={6} label="Charts 6"></option>
          </select>

          <button
            type="submit"
            className="submit"
            disabled={isPending || isTooLarge}
          >
            {isPending ? "Uploading..." : "Build dashboard"}
          </button>
        </form>
      </div>
    </div>
  );
};

export default UploadForm;
