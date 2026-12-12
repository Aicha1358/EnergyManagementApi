import { lazy, Suspense, type ComponentType } from "react";
import { Route, Routes } from "react-router-dom";
import { RequireAuth, RequirePermission } from "./auth/RequireAuth";
import { PageLoader } from "./components/ui";
import { AppLayout } from "./layout/AppLayout";
import { HouseProvider } from "./layout/HouseContext";
import { navigation } from "./layout/navigation";
import { ForgotPasswordPage } from "./pages/auth/ForgotPasswordPage";
import { LoginPage } from "./pages/auth/LoginPage";
import { RegisterPage } from "./pages/auth/RegisterPage";
import { ResetPasswordPage } from "./pages/auth/ResetPasswordPage";
import { ComingSoonPage } from "./pages/ComingSoonPage";
import { HomePage } from "./pages/public/HomePage";

// App pages load on demand, so the public pages stay small.
const named = <K extends string>(load: () => Promise<Record<K, ComponentType>>, name: K) =>
  lazy(() => load().then((m) => ({ default: m[name] })));
const DashboardPage = named(() => import("./pages/dashboard/DashboardPage"), "DashboardPage");
const HeatMapPage = named(() => import("./pages/heatmap/HeatMapPage"), "HeatMapPage");
const HousesPage = named(() => import("./pages/houses/HousesPage"), "HousesPage");
const FloorPlanPage = named(() => import("./pages/floorplan/FloorPlanPage"), "FloorPlanPage");
const DetectionPage = named(() => import("./pages/detection/DetectionPage"), "DetectionPage");
const SimulationsPage = named(() => import("./pages/simulations/SimulationsPage"), "SimulationsPage");
const AdminOverviewPage = named(() => import("./pages/admin/AdminOverviewPage"), "AdminOverviewPage");

const pages: Record<string, React.ReactNode> = {
  "/dashboard": <DashboardPage />,
  "/heat-map": <HeatMapPage />,
  "/houses": <HousesPage />,
  "/floor-plan": <FloorPlanPage />,
  "/detection": <DetectionPage />,
  "/simulations": <SimulationsPage />,
  "/admin": <AdminOverviewPage />,
};

export default function App() {
  return (
    <Routes>
      <Route path="/" element={<HomePage />} />
      <Route path="/login" element={<LoginPage />} />
      <Route path="/register" element={<RegisterPage />} />
      <Route path="/forgot-password" element={<ForgotPasswordPage />} />
      <Route path="/reset-password" element={<ResetPasswordPage />} />

      <Route element={<RequireAuth><HouseProvider><AppLayout /></HouseProvider></RequireAuth>}>
        {navigation.flatMap((g) => g.items).map((item) => (
          <Route
            key={item.to}
            path={item.to}
            element={<RequirePermission permission={item.permission}><Suspense fallback={<PageLoader />}>{pages[item.to] ?? <ComingSoonPage title={item.label} />}</Suspense></RequirePermission>}
          />
        ))}
        <Route path="/profile" element={<ComingSoonPage title="Profile" />} />
      </Route>
      <Route path="*" element={<HomePage />} />
    </Routes>
  );
}
