import { Route, Routes, useMatch } from "react-router-dom";
import Header from "./components/Header/Header";
import Sidebar from "./components/Sidebar/Sidebar";
import { ThemeProvider } from "./hooks/contexts/ThemeProvider";
import { useGetDashboardList } from "./hooks/useGetDashboardList";
import DashboardPage from "./pages/DashboardPage";
import UploadPage from "./pages/UploadPage";
import UsagePage from "./pages/UsagePage";

function App() {
  const match = useMatch("/dashboard/:id");
  const activeId = match?.params.id;
  const { data } = useGetDashboardList();

  return (
    <ThemeProvider>
      <div className="app-shell">
        <Header />
        <div className="app-layout">
          <Sidebar items={data ?? []} activeId={activeId} />
          <main className="app-main">
            <Routes>
              <Route path="/" element={<UploadPage />} />
              <Route path="/dashboard/:id" element={<DashboardPage />} />
              <Route path="/usage" element={<UsagePage />} />
            </Routes>
          </main>
        </div>
      </div>
    </ThemeProvider>
  );
}

export default App;
