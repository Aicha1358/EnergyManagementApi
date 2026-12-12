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
const ComparisonPage = named(() => import("./pages/comparison/ComparisonPage"), "ComparisonPage");
const ForecastPage = named(() => import("./pages/forecast/ForecastPage"), "ForecastPage");
const RecommendationsPage = named(() => import("./pages/recommendations/RecommendationsPage"), "RecommendationsPage");
const WhatIfPage = named(() => import("./pages/whatif/WhatIfPage"), "WhatIfPage");
const GoalsPage = named(() => import("./pages/goals/GoalsPage"), "GoalsPage");
const ReportsPage = named(() => import("./pages/reports/ReportsPage"), "ReportsPage");
const AdminOverviewPage = named(() => import("./pages/admin/AdminOverviewPage"), "AdminOverviewPage");
const UsersPage = named(() => import("./pages/admin/UsersPage"), "UsersPage");
const RolesPage = named(() => import("./pages/admin/RolesPage"), "RolesPage");
const CataloguePage = named(() => import("./pages/admin/CataloguePage"), "CataloguePage");
const AllHousesPage = named(() => import("./pages/admin/AllHousesPage"), "AllHousesPage");
const ProfilePage = named(() => import("./pages/profile/ProfilePage"), "ProfilePage");

const pages: Record<string, React.ReactNode> = {
  "/dashboard": <DashboardPage />,
  "/heat-map": <HeatMapPage />,
  "/houses": <HousesPage />,
  "/floor-plan": <FloorPlanPage />,
  "/detection": <DetectionPage />,
  "/simulations": <SimulationsPage />,
  "/comparison": <ComparisonPage />,
  "/forecast": <ForecastPage />,
  "/recommendations": <RecommendationsPage />,
  "/what-if": <WhatIfPage />,
  "/goals": <GoalsPage />,
  "/reports": <ReportsPage />,
  "/admin": <AdminOverviewPage />,
  "/admin/users": <UsersPage />,
  "/admin/roles": <RolesPage />,
  "/admin/catalogue": <CataloguePage />,
  "/all-houses": <AllHousesPage />,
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
            element={<RequirePermission permission={item.permission}><Suspense fallback={<PageLoader />}>{pages[item.to]}</Suspense></RequirePermission>}
          />
        ))}
        <Route path="/profile" element={<Suspense fallback={<PageLoader />}><ProfilePage /></Suspense>} />
      </Route>
      <Route path="*" element={<HomePage />} />
    </Routes>
  );
}
