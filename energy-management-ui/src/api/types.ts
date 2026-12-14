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

export type RecommendationStatus = "Pending" | "Applied" | "Rejected";
export type WhatIfActionType = "ShiftToNight" | "ReduceUsage" | "ReplaceDevice" | "ChangeTariff";
export type ForecastMethod = "LinearRegression" | "MovingAverage";

export interface Comparison {
  houseId: number;
  simulationId: number;
  asOf: string;
  currentMonthStart: string;
  previousMonthStart: string;
  hasPreviousMonth: boolean;
  currentKwh: number;
  currentCostTl: number;
  previousKwh?: number | null;
  previousCostTl?: number | null;
  comparedDays: number;
  differenceKwh?: number | null;
  differenceTl?: number | null;
  differencePercent?: number | null;
  days: { day: number; currentKwh?: number | null; currentCostTl?: number | null; previousKwh?: number | null; previousCostTl?: number | null }[];
  appliances: ApplianceConsumption[];
}

export interface Forecast {
  houseId: number;
  simulationId: number;
  asOf: string;
  method: ForecastMethod;
  trainingDays: number;
  slope?: number | null;
  intercept?: number | null;
  mapePercent?: number | null;
  mapeDays: number;
  days: { date: string; temperatureC: number; temperatureSource: string; predictedKwh: number; predictedCostTl: number }[];
  tracked: { date: string; predictedKwh: number; actualKwh: number; errorPercent?: number | null; temperatureC?: number | null }[];
  history: { date: string; actualKwh: number; predictedKwh?: number | null; temperatureC: number }[];
  trackedMapePercent?: number | null;
}

export interface Recommendation {
  recommendationId: number;
  houseId: number;
  deviceId?: number | null;
  deviceName?: string | null;
  outletId?: number | null;
  recType: RecommendationType;
  message: string;
  estSavingKwh: number;
  estSavingTl: number;
  status: RecommendationStatus;
  createdAt: string;
}

export interface RecommendationList {
  houseId: number;
  pendingSavingKwh: number;
  pendingSavingTl: number;
  appliedSavingKwh: number;
  appliedSavingTl: number;
  items: Recommendation[];
}

export interface WhatIfAction {
  actionType: WhatIfActionType;
  deviceId?: number | null;
  newStartHour?: number | null;
  hoursReduced?: number | null;
  newTemplateId?: number | null;
  newTariffId?: number | null;
}

export interface WhatIfActionResult extends WhatIfAction {
  deviceName?: string | null;
  newTemplateName?: string | null;
  newTariffName?: string | null;
  savingKwh: number;
  savingTl: number;
}

export interface WhatIfResult {
  scenarioId?: number | null;
  scenarioName?: string | null;
  createdAt?: string | null;
  houseId: number;
  baseSimulationId: number;
  baselineKwh: number;
  baselineCostTl: number;
  resultKwh: number;
  resultCostTl: number;
  savingKwh: number;
  savingTl: number;
  savingPercentTl: number;
  baselineKwhByHour?: number[] | null;
  resultKwhByHour?: number[] | null;
  actions: WhatIfActionResult[];
}

export interface Goal {
  goalId: number;
  houseId: number;
  goalMonth: string;
  targetKwh?: number | null;
  targetCostTl?: number | null;
  alertAt80: boolean;
  alertOnExceed: boolean;
  alertUnidentified: boolean;
}

export type SaveGoalRequest = Omit<Goal, "goalId" | "houseId">;

export interface Report {
  houseId: number;
  houseName: string;
  ownerName: string;
  city: string;
  address?: string | null;
  areaM2: number;
  residentCount: number;
  houseType: string;
  heatingType: string;
  tariffName: string;
  simulationId: number;
  scenario: ScenarioType;
  from: string;
  to: string;
  days: number;
  generatedAt: string;
  totalKwh: number;
  totalCostTl: number;
  standbyKwh: number;
  dailyAverageKwh: number;
  dailyAverageCostTl: number;
  kwhPerM2: number;
  rooms: { roomId?: number | null; roomName: string; roomType?: RoomType | null; applianceCount: number; totalKwh: number; costTl: number; sharePercent: number }[];
  appliances: { deviceId?: number | null; deviceName: string; categoryName?: string | null; roomName?: string | null; energyClass?: string | null; ratedPowerW?: number | null; totalKwh: number; standbyKwh: number; costTl: number; sharePercent: number }[];
  months: { year: number; month: number; days: number; totalKwh: number; costTl: number; goalKwh?: number | null; goalCostTl?: number | null }[];
  recommendations: { recType: RecommendationType; status: RecommendationStatus; message: string; estSavingKwh: number; estSavingTl: number }[];
}

export interface User {
  userId: number;
  fullName: string;
  email: string;
  phone?: string | null;
  roleId: number;
  roleName: string;
  isActive: boolean;
  emailNotifications: boolean;
  houseCount: number;
  createdAt: string;
  lastLogin?: string | null;
}

export interface CreateUserRequest {
  fullName: string;
  email: string;
  phone?: string;
  password: string;
  roleId: number;
}

export interface Role {
  roleId: number;
  roleName: string;
  userCount: number;
  permissionKeys: string[];
}

export interface PermissionInfo {
  permissionId: number;
  permissionKey: string;
  description?: string | null;
}

export interface Profile {
  userId: number;
  fullName: string;
  email: string;
  phone?: string | null;
  roleName: string;
  emailNotifications: boolean;
  createdAt: string;
  lastLogin?: string | null;
  houses: { houseId: number; houseName: string; city: string }[];
}

export interface SaveTemplateRequest {
  categoryId: number;
  templateName: string;
  ratedPowerW: number;
  minPowerW: number;
  maxPowerW: number;
  standbyPowerW: number;
  avgDailyHours: number;
  isShiftable: boolean;
  isPortable: boolean;
}
