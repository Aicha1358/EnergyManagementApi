// Shapes of the API's DTOs (enums travel as strings).

export type HouseType = "Apartment" | "Detached" | "Duplex" | "Other";
export type HeatingType = "NaturalGasBoiler" | "CentralHeating" | "ElectricHeater" | "HeatPump" | "AirConditioner" | "Stove";
export type ScenarioType = "Normal" | "Winter" | "Summer" | "Holiday" | "Saving";
export type SimulationStatus = "Pending" | "Running" | "Completed" | "Failed";
export type AlertType = "GoalReached80" | "GoalExceeded" | "AbnormalConsumption" | "UnidentifiedLoad";

export interface CurrentUser {
  userId: number;
  fullName: string;
  email: string;
  roleName: string;
  permissions: string[];
}

export interface AuthResponse {
  accessToken: string;
  expiresAt: string;
  user: CurrentUser;
}

export interface House {
  houseId: number;
  userId: number;
  ownerName: string;
  tariffId: number;
  tariffName: string;
  houseName: string;
  city: string;
  address?: string | null;
  areaM2: number;
  residentCount: number;
  houseType: HouseType;
  heatingType: HeatingType;
  roomCount: number;
  deviceCount: number;
  createdAt: string;
}

export interface SaveHouseRequest {
  houseName: string;
  city: string;
  address?: string | null;
  areaM2: number;
  residentCount: number;
  houseType: HouseType;
  heatingType: HeatingType;
  tariffId: number;
}

export interface TariffRate {
  rateId: number;
  periodName: string;
  startHour: number;
  endHour: number;
  pricePerKwh: number;
}

export interface Tariff {
  tariffId: number;
  tariffName: string;
  description?: string | null;
  rates: TariffRate[];
}

export interface DailyConsumption {
  date: string;
  totalKwh: number;
  totalCostTl: number;
}

export interface MonthlyConsumption {
  year: number;
  month: number;
  daysCovered: number;
  totalKwh: number;
  totalCostTl: number;
}

export interface ApplianceConsumption {
  deviceId?: number | null;
  deviceName: string;
  categoryName?: string | null;
  roomId?: number | null;
  roomName?: string | null;
  totalKwh: number;
  standbyKwh: number;
  costTl: number;
  sharePercent: number;
  changePercent?: number | null;
}

export interface GoalProgress {
  goalId: number;
  targetKwh?: number | null;
  targetCostTl?: number | null;
  kwhUsedPercent?: number | null;
  costUsedPercent?: number | null;
  kwhProjectedPercent?: number | null;
  costProjectedPercent?: number | null;
}

export interface Dashboard {
  houseId: number;
  simulationId: number;
  scenario: ScenarioType;
  asOf: string;
  monthStart: string;
  todayKwh: number;
  todayCostTl: number;
  weekKwh: number;
  weekCostTl: number;
  monthKwh: number;
  monthCostTl: number;
  estimatedBillTl: number;
  isBillEstimated: boolean;
  monthStandbyKwh: number;
  standbySharePercent: number;
  goal?: GoalProgress | null;
  week: DailyConsumption[];
  monthDays: DailyConsumption[];
  months: MonthlyConsumption[];
  topAppliances: ApplianceConsumption[];
}

export interface Simulation {
  simulationId: number;
  houseId: number;
  startDate: string;
  endDate: string;
  scenario: ScenarioType;
  status: SimulationStatus;
  createdAt: string;
  readingCount: number;
  totalKwh: number;
  totalCostTl: number;
}

export interface RunSimulationRequest {
  houseId: number;
  startDate: string;
  endDate: string;
  scenario: ScenarioType;
  includeUnidentifiedLoads: boolean;
}

export interface AlertItem {
  alertId: number;
  houseId: number;
  outletId?: number | null;
  outletName?: string | null;
  alertType: AlertType;
  message: string;
  isRead: boolean;
  emailSent: boolean;
  createdAt: string;
}

export interface AlertList {
  houseId: number;
  unreadCount: number;
  items: AlertItem[];
}

export interface HomeStats {
  houseCount: number;
  cityCount: number;
  applianceCount: number;
  catalogueModelCount: number;
  simulationCount: number;
  simulatedKwh: number;
  recommendationCount: number;
  appliedSavingTl: number;
}

export interface NamedCount {
  name: string;
  count: number;
}

export interface SystemOverview {
  userCount: number;
  activeUserCount: number;
  newUsersLast30Days: number;
  usersByRole: NamedCount[];
  houseCount: number;
  housesByCity: NamedCount[];
  roomCount: number;
  outletCount: number;
  applianceCount: number;
  catalogueModelCount: number;
  simulationCount: number;
  completedSimulationCount: number;
  failedSimulationCount: number;
  readingCount: number;
  simulatedKwh: number;
  pendingRecommendationCount: number;
  appliedRecommendationCount: number;
  appliedSavingTl: number;
  savedScenarioCount: number;
  alertCount: number;
  unreadAlertCount: number;
  recentUsers: { userId: number; fullName: string; email: string; roleName: string; isActive: boolean; createdAt: string; lastLogin?: string | null }[];
  recentSimulations: { simulationId: number; houseId: number; houseName: string; startDate: string; endDate: string; scenario: ScenarioType; status: SimulationStatus; createdAt: string }[];
}

export type RoomType = "LivingRoom" | "Kitchen" | "Bedroom" | "Bathroom" | "ChildRoom" | "Hall" | "Office" | "Other";
export type OutletType = "FixedAppliance" | "Free" | "LightingCircuit";
export type DetectionMethod = "Manual" | "PowerSignature";
export type RecommendationType = "TimeShifting" | "TariffChange" | "Standby" | "ApplianceReplacement";
export const energyClasses = ["A+++", "A++", "A+", "A", "B", "C", "D", "E", "F", "G"] as const;

export interface RoomRect {
  posX: number;
  posY: number;
  width: number;
  height: number;
}

export interface Room extends RoomRect {
  roomId: number;
  houseId: number;
  roomName: string;
  roomType: RoomType;
  floorNo: number;
  outletCount: number;
}

export interface SaveRoomRequest extends RoomRect {
  roomName: string;
  roomType: RoomType;
  floorNo: number;
}

export interface ConnectedDevice {
  connectionId: number;
  deviceId: number;
  deviceName: string;
  pluggedAt: string;
  detection: DetectionMethod;
  isConfirmed: boolean;
}

export interface Outlet {
  outletId: number;
  roomId: number;
  roomName: string;
  outletName: string;
  outletType: OutletType;
  isActive: boolean;
  connectedDevices: ConnectedDevice[];
}

export interface SaveOutletRequest {
  outletName: string;
  outletType: OutletType;
  isActive: boolean;
}

export interface Device {
  deviceId: number;
  houseId: number;
  categoryId: number;
  categoryName: string;
  templateId?: number | null;
  templateName?: string | null;
  deviceName: string;
  brand?: string | null;
  energyClass?: string | null;
  ratedPowerW: number;
  standbyPowerW: number;
  avgDailyHours: number;
  isShiftable: boolean;
  isPortable: boolean;
  isActive: boolean;
  createdAt: string;
  currentOutletId?: number | null;
  currentOutletName?: string | null;
  currentRoomName?: string | null;
}

export interface CreateDeviceRequest {
  houseId: number;
  templateId?: number;
  deviceName: string;
  brand?: string;
  energyClass?: string;
  outletId?: number;
}

export interface UpdateDeviceRequest {
  deviceName: string;
  brand?: string | null;
  energyClass?: string | null;
  ratedPowerW: number;
  standbyPowerW: number;
  avgDailyHours: number;
  isShiftable: boolean;
  isPortable: boolean;
  isActive: boolean;
}

export interface DeviceCategory {
  categoryId: number;
  categoryName: string;
  description?: string | null;
}

export interface DeviceTemplate {
  templateId: number;
  categoryId: number;
  categoryName: string;
  templateName: string;
  ratedPowerW: number;
  minPowerW: number;
  maxPowerW: number;
  standbyPowerW: number;
  avgDailyHours: number;
  isShiftable: boolean;
  isPortable: boolean;
}

export interface HeatMapRoom extends RoomRect {
  roomId: number;
  roomName: string;
  roomType: RoomType;
  floorNo: number;
  totalKwh: number;
  costTl: number;
  sharePercent: number;
  intensity: number;
  changePercent?: number | null;
}

export interface HeatMap {
  houseId: number;
  simulationId: number;
  monthStart: string;
  asOf: string;
  hasPreviousMonth: boolean;
  totalKwh: number;
  totalCostTl: number;
  unassignedKwh: number;
  rooms: HeatMapRoom[];
}

export interface RoomConsumption {
  roomId: number;
  roomName: string;
  simulationId: number;
  monthStart: string;
  asOf: string;
  totalKwh: number;
  costTl: number;
  previousMonthKwh?: number | null;
  changePercent?: number | null;
  appliances: ApplianceConsumption[];
  recommendations: { recommendationId: number; deviceId?: number | null; recType: RecommendationType; message: string; estSavingKwh: number; estSavingTl: number }[];
}

export interface DetectionCandidate {
  templateId: number;
  templateName: string;
  categoryName?: string | null;
  typicalPowerW: number;
  minPowerW: number;
  maxPowerW: number;
  score: number;
}

export interface DetectedLoad {
  avgPowerW: number;
  minPowerW: number;
  maxPowerW: number;
  days: number;
  totalKwh: number;
  firstSeen: string;
  lastSeen: string;
  isUnidentified: boolean;
  candidates: DetectionCandidate[];
}

export interface Detection {
  houseId: number;
  simulationId: number;
  from: string;
  to: string;
  outlets: { outletId: number; outletName: string; roomName?: string | null; currentDeviceName?: string | null; loads: DetectedLoad[] }[];
}
