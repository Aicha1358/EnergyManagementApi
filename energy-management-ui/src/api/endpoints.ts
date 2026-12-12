import { api } from "./client";
import type {
  AlertList, AuthResponse, CurrentUser, Dashboard, HomeStats, House, RunSimulationRequest,
  SaveHouseRequest, Simulation, SystemOverview, Tariff,
} from "./types";

export const authApi = {
  login: (email: string, password: string) => api.post<AuthResponse>("Auth/Login", { email, password }),
  register: (body: { fullName: string; email: string; phone?: string; password: string }) => api.post<AuthResponse>("Auth/Register", body),
  forgotPassword: (email: string) => api.post<void>("Auth/ForgotPassword", { email }),
  resetPassword: (token: string, newPassword: string) => api.post<void>("Auth/ResetPassword", { token, newPassword }),
  me: () => api.get<CurrentUser>("Auth/Me"),
};

export const houseApi = {
  mine: () => api.get<House[]>("House/GetMyHouses"),
  all: () => api.get<House[]>("House/GetAll"),
  byId: (id: number) => api.get<House>(`House/GetById/${id}`),
  create: (body: SaveHouseRequest) => api.post<House>("House", body),
  update: (id: number, body: SaveHouseRequest) => api.put<House>(`House/${id}`, body),
  remove: (id: number) => api.delete(`House/${id}`),
};

export const tariffApi = {
  all: () => api.get<Tariff[]>("Tariff/GetAll"),
};

export interface ConsumptionQuery {
  simulationId?: number;
  asOf?: string;
}

export const dashboardApi = {
  get: (houseId: number, query?: ConsumptionQuery) => api.get<Dashboard>(`Dashboard/${houseId}`, { ...query }),
};

export const simulationApi = {
  byHouse: (houseId: number) => api.get<Simulation[]>(`Simulation/GetByHouse/${houseId}`),
  run: (body: RunSimulationRequest) => api.post<Simulation>("Simulation/Run", body),
  remove: (id: number) => api.delete(`Simulation/${id}`),
};

export const alertApi = {
  byHouse: (houseId: number, unreadOnly = false) => api.get<AlertList>(`Alert/GetByHouse/${houseId}`, { unreadOnly }),
  markRead: (id: number) => api.put<void>(`Alert/${id}/Read`),
  markAllRead: (houseId: number) => api.put<number>(`Alert/ReadAll/${houseId}`),
  remove: (id: number) => api.delete(`Alert/${id}`),
};

export const overviewApi = {
  home: () => api.get<HomeStats>("Overview/Home"),
  system: () => api.get<SystemOverview>("Overview/System"),
};

import type {
  CreateDeviceRequest, Detection, Device, DeviceCategory, DeviceTemplate, HeatMap, Outlet, Room, RoomConsumption,
  RoomRect, SaveOutletRequest, SaveRoomRequest, UpdateDeviceRequest,
} from "./types";

export const roomApi = {
  byHouse: (houseId: number) => api.get<Room[]>(`Room/GetByHouse/${houseId}`),
  create: (body: SaveRoomRequest & { houseId: number }) => api.post<Room>("Room", body),
  update: (id: number, body: SaveRoomRequest) => api.put<Room>(`Room/${id}`, body),
  updateLayout: (houseId: number, rooms: (RoomRect & { roomId: number })[]) => api.put<Room[]>("Room/UpdateLayout", { houseId, rooms }),
  remove: (id: number) => api.delete(`Room/${id}`),
};

export const outletApi = {
  byHouse: (houseId: number) => api.get<Outlet[]>(`Outlet/GetByHouse/${houseId}`),
  create: (body: SaveOutletRequest & { roomId: number }) => api.post<Outlet>("Outlet", body),
  update: (id: number, body: SaveOutletRequest) => api.put<Outlet>(`Outlet/${id}`, body),
  remove: (id: number) => api.delete(`Outlet/${id}`),
};

export const deviceApi = {
  byHouse: (houseId: number) => api.get<Device[]>(`Device/GetByHouse/${houseId}`),
  create: (body: CreateDeviceRequest) => api.post<Device>("Device", body),
  update: (id: number, body: UpdateDeviceRequest) => api.put<Device>(`Device/${id}`, body),
  remove: (id: number) => api.delete(`Device/${id}`),
  plug: (id: number, outletId: number) => api.post<Device>(`Device/${id}/Plug`, { outletId }),
  unplug: (id: number) => api.post<Device>(`Device/${id}/Unplug`),
};

export const catalogueApi = {
  categories: () => api.get<DeviceCategory[]>("Catalogue/GetCategories"),
  templates: (categoryId?: number) => api.get<DeviceTemplate[]>("Catalogue/GetTemplates", { categoryId }),
};

export const heatMapApi = {
  get: (houseId: number, query?: ConsumptionQuery) => api.get<HeatMap>(`HeatMap/${houseId}`, { ...query }),
  room: (roomId: number, query?: ConsumptionQuery) => api.get<RoomConsumption>(`HeatMap/Room/${roomId}`, { ...query }),
};

export const detectionApi = {
  get: (houseId: number, query?: ConsumptionQuery) => api.get<Detection>(`Detection/${houseId}`, { ...query }),
  confirm: (houseId: number, body: { outletId: number; templateId?: number; deviceId?: number; deviceName?: string; energyClass?: string }) =>
    api.post<Device>(`Detection/Confirm/${houseId}`, body),
};
