import { useEffect, useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import { LayoutGrid, Pencil, Plug, PlugZap, Plus, Power, Save, Trash2, Undo2, Unplug } from "lucide-react";
import { ApiError } from "../../api/client";
import { deviceApi, outletApi, roomApi } from "../../api/endpoints";
import type { Device, Outlet, Room, RoomRect, SaveOutletRequest, SaveRoomRequest, UpdateDeviceRequest } from "../../api/types";
import { FloorPlanCanvas, findFreeSpot, type PlanRoom } from "../../components/floorplan/FloorPlanCanvas";
import { roomIcon, roomTint } from "../../components/floorplan/roomStyle";
import { NoHouse } from "../../components/NoHouse";
import { Banner, ConfirmButton, EmptyState, PageHeader, PageLoader } from "../../components/ui";
import { useHouse } from "../../layout/HouseContext";
import { fmtNum, words } from "../../lib/format";
import { DeviceFormModal, type NewDevice } from "./DeviceFormModal";
import { OutletFormModal, outletTypeText } from "./OutletFormModal";
import { RoomFormModal } from "./RoomFormModal";

const errorText = (e: unknown) => (e instanceof ApiError || e instanceof Error ? e.message : null);

export function FloorPlanPage() {
  const { house, loading } = useHouse();
  const houseId = house?.houseId;
  const qc = useQueryClient();

  const rooms = useQuery({ queryKey: ["rooms", houseId], queryFn: () => roomApi.byHouse(houseId!), enabled: !!houseId });
  const outlets = useQuery({ queryKey: ["outlets", houseId], queryFn: () => outletApi.byHouse(houseId!), enabled: !!houseId });
  const devices = useQuery({ queryKey: ["devices", houseId], queryFn: () => deviceApi.byHouse(houseId!), enabled: !!houseId });

  const [selectedRoomId, setSelectedRoomId] = useState<number | null>(null);
  const [layout, setLayout] = useState<Record<number, RoomRect>>({});
  const [roomModal, setRoomModal] = useState<{ room: Room | null } | null>(null);
  const [outletModal, setOutletModal] = useState<{ outlet: Outlet | null } | null>(null);
  const [deviceModal, setDeviceModal] = useState<{ device: Device | null; outletId?: number | null } | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  // Forget unsaved moves when the house changes.
  useEffect(() => {
    setLayout({});
    setSelectedRoomId(null);
  }, [houseId]);

  const refresh = () => {
    qc.invalidateQueries({ queryKey: ["rooms", houseId] });
    qc.invalidateQueries({ queryKey: ["outlets", houseId] });
    qc.invalidateQueries({ queryKey: ["devices", houseId] });
    qc.invalidateQueries({ queryKey: ["houses"] });
  };

  const saveRoom = useMutation({
    mutationFn: (body: SaveRoomRequest) =>
      roomModal?.room ? roomApi.update(roomModal.room.roomId, body) : roomApi.create({ ...body, houseId: houseId! }),
    onSuccess: (room) => { setRoomModal(null); setSelectedRoomId(room.roomId); refresh(); },
  });
  const deleteRoom = useMutation({
    mutationFn: (id: number) => roomApi.remove(id),
    onSuccess: () => { setSelectedRoomId(null); refresh(); },
    onError: (e) => setNotice(errorText(e)),
  });
  const saveLayout = useMutation({
    mutationFn: () => roomApi.updateLayout(houseId!, Object.entries(layout).map(([id, r]) => ({ roomId: Number(id), ...r }))),
    onSuccess: () => { setLayout({}); setNotice(null); refresh(); },
    onError: (e) => setNotice(errorText(e)),
  });
  const saveOutlet = useMutation({
    mutationFn: (body: SaveOutletRequest) =>
      outletModal?.outlet ? outletApi.update(outletModal.outlet.outletId, body) : outletApi.create({ ...body, roomId: selectedRoomId! }),
    onSuccess: () => { setOutletModal(null); refresh(); },
  });
  const deleteOutlet = useMutation({ mutationFn: (id: number) => outletApi.remove(id), onSuccess: refresh, onError: (e) => setNotice(errorText(e)) });
  const createDevice = useMutation({
    mutationFn: (body: NewDevice) => deviceApi.create({ ...body, houseId: houseId! }),
    onSuccess: () => { setDeviceModal(null); refresh(); },
  });
  const updateDevice = useMutation({
    mutationFn: ({ id, body }: { id: number; body: UpdateDeviceRequest }) => deviceApi.update(id, body),
    onSuccess: () => { setDeviceModal(null); refresh(); },
  });
  const deleteDevice = useMutation({ mutationFn: (id: number) => deviceApi.remove(id), onSuccess: refresh, onError: (e) => setNotice(errorText(e)) });
  const plug = useMutation({
    mutationFn: ({ deviceId, outletId }: { deviceId: number; outletId: number }) => deviceApi.plug(deviceId, outletId),
    onSuccess: () => { setNotice(null); refresh(); },
    onError: (e) => setNotice(errorText(e)),
  });
  const unplug = useMutation({ mutationFn: (id: number) => deviceApi.unplug(id), onSuccess: refresh, onError: (e) => setNotice(errorText(e)) });

  const roomList = rooms.data ?? [];
  const outletList = outlets.data ?? [];
  const deviceList = devices.data ?? [];
  const selectedRoom = roomList.find((r) => r.roomId === selectedRoomId) ?? null;
  const roomOutlets = outletList.filter((o) => o.roomId === selectedRoomId);
  const unplugged = deviceList.filter((d) => !d.currentOutletId);
  const devicesById = useMemo(() => new Map(deviceList.map((d) => [d.deviceId, d])), [deviceList]);
  const dirty = Object.keys(layout).length > 0;

  const planRooms: PlanRoom[] = roomList.map((r) => {
    const rect = layout[r.roomId] ?? r;
    const Icon = roomIcon[r.roomType];
    const count = outletList.filter((o) => o.roomId === r.roomId).reduce((n, o) => n + o.connectedDevices.length, 0);
    return {
      id: r.roomId,
      ...rect,
      posX: Number(rect.posX), posY: Number(rect.posY), width: Number(rect.width), height: Number(rect.height),
      fill: roomTint[r.roomType],
      content: (
        <>
          <Icon className="h-5 w-5 text-slate-500" />
          <span className="mt-1 line-clamp-2 text-xs font-semibold text-slate-800">{r.roomName}</span>
          <span className="text-[11px] text-slate-500">{r.outletCount} outlets · {count} appliances</span>
        </>
      ),
    };
  });

  if (loading) return <PageLoader />;
  if (!house) return <NoHouse />;
  if (rooms.isLoading || outlets.isLoading || devices.isLoading) return <PageLoader />;

  return (
    <>
      <PageHeader
        title="Floor plan & devices"
        subtitle={<>Draw the rooms of {house.houseName}, add outlets and plug appliances in. Drag a room to move it; drag its corner to resize.</>}
        actions={
          <>
            {dirty && (
              <>
                <button className="btn-ghost" onClick={() => setLayout({})}><Undo2 className="h-4 w-4" /> Discard moves</button>
                <button className="btn-primary" onClick={() => saveLayout.mutate()} disabled={saveLayout.isPending}><Save className="h-4 w-4" /> Save layout</button>
              </>
            )}
            <button className={dirty ? "btn-secondary" : "btn-primary"} onClick={() => setRoomModal({ room: null })}><Plus className="h-4 w-4" /> Add room</button>
          </>
        }
      />

      {notice && <div className="mb-4"><Banner>{notice}</Banner></div>}

      {roomList.length === 0 ? (
        <div className="card">
          <EmptyState
            icon={<LayoutGrid className="h-6 w-6" />}
            title="No rooms yet"
            text="Start with the rooms of the house. Each room gets a place on the plan, then outlets and appliances."
            action={<button className="btn-primary" onClick={() => setRoomModal({ room: null })}><Plus className="h-4 w-4" /> Add the first room</button>}
          />
        </div>
      ) : (
        <div className="grid gap-5 xl:grid-cols-[minmax(0,1fr)_400px]">
          <div className="space-y-5">
            <FloorPlanCanvas
              rooms={planRooms}
              selectedId={selectedRoomId}
              onSelect={setSelectedRoomId}
              editable
              onChange={(id, rect) => setLayout((l) => ({ ...l, [id]: rect }))}
              footer={<p className="text-xs text-slate-400">The plan is a grid of 100 × 100 cells. {dirty ? "You have unsaved moves." : "Click a room to manage its outlets."}</p>}
            />

            <div className="card p-5">
              <div className="mb-3 flex items-center justify-between">
                <h2 className="font-semibold">Unplugged appliances</h2>
                <button className="btn-secondary" onClick={() => setDeviceModal({ device: null })}><Plus className="h-4 w-4" /> Add appliance</button>
              </div>
              {unplugged.length === 0 ? (
                <p className="text-sm text-slate-500">Every appliance is plugged in. Portable ones can be moved between outlets at any time.</p>
              ) : (
                <ul className="divide-y divide-slate-100">
                  {unplugged.map((d) => (
                    <DeviceRow key={d.deviceId} device={d} onEdit={() => setDeviceModal({ device: d })} onDelete={() => deleteDevice.mutate(d.deviceId)}>
                      {selectedRoom && roomOutlets.some((o) => o.isActive) ? (
                        <select
                          className="input h-8 w-44 py-0 text-xs"
                          value=""
                          onChange={(e) => plug.mutate({ deviceId: d.deviceId, outletId: Number(e.target.value) })}
                        >
                          <option value="">Plug into {selectedRoom.roomName}…</option>
                          {roomOutlets.filter((o) => o.isActive).map((o) => <option key={o.outletId} value={o.outletId}>{o.outletName}</option>)}
                        </select>
                      ) : (
                        <span className="text-xs text-slate-400">Select a room to plug in</span>
                      )}
                    </DeviceRow>
                  ))}
                </ul>
              )}
            </div>
          </div>

          <aside className="card h-fit p-5">
            {!selectedRoom ? (
              <div className="py-10 text-center text-sm text-slate-500">
                <LayoutGrid className="mx-auto mb-2 h-6 w-6 text-slate-300" />
                Select a room on the plan to see its outlets and appliances.
                <p className="mt-4 text-xs text-slate-400">{roomList.length} rooms · {outletList.length} outlets · {deviceList.length} appliances</p>
              </div>
            ) : (
              <>
                <div className="flex items-start justify-between gap-3">
                  <div>
                    <h2 className="text-lg font-semibold">{selectedRoom.roomName}</h2>
                    <p className="text-sm text-slate-500">{words(selectedRoom.roomType)} · floor {selectedRoom.floorNo}</p>
                  </div>
                  <div className="flex">
                    <button className="btn-ghost px-2" title="Edit room" onClick={() => setRoomModal({ room: selectedRoom })}><Pencil className="h-4 w-4" /></button>
                    <ConfirmButton
                      label={<Trash2 className="h-4 w-4 text-rose-600" />}
                      confirmLabel="Delete room?"
                      className="btn-ghost px-2"
                      busy={deleteRoom.isPending}
                      onConfirm={() => deleteRoom.mutate(selectedRoom.roomId)}
                    />
                  </div>
                </div>

                <div className="mt-5 mb-2 flex items-center justify-between">
                  <h3 className="text-sm font-semibold text-slate-700">Outlets</h3>
                  <button className="btn-ghost h-8 px-2 text-xs" onClick={() => setOutletModal({ outlet: null })}><Plus className="h-3.5 w-3.5" /> Add outlet</button>
                </div>
                {roomOutlets.length === 0 ? (
                  <p className="rounded-lg bg-slate-50 p-4 text-sm text-slate-500">No outlets in this room yet. Add one to plug appliances in.</p>
                ) : (
                  <ul className="space-y-3">
                    {roomOutlets.map((o) => (
                      <li key={o.outletId} className={`rounded-xl border p-3 ${o.isActive ? "border-slate-200" : "border-dashed border-slate-300 bg-slate-50"}`}>
                        <div className="flex items-start justify-between gap-2">
                          <div className="flex items-start gap-2">
                            <span className="mt-0.5 rounded-lg bg-brand-50 p-1.5 text-brand-700">{o.outletType === "LightingCircuit" ? <Power className="h-4 w-4" /> : <Plug className="h-4 w-4" />}</span>
                            <div>
                              <p className="text-sm font-medium">{o.outletName}{!o.isActive && <span className="ml-2 text-xs text-slate-400">inactive</span>}</p>
                              <p className="text-xs text-slate-500">{outletTypeText[o.outletType].label}</p>
                            </div>
                          </div>
                          <div className="flex">
                            <button className="btn-ghost h-7 px-1.5" title="Edit outlet" onClick={() => setOutletModal({ outlet: o })}><Pencil className="h-3.5 w-3.5" /></button>
                            <ConfirmButton label={<Trash2 className="h-3.5 w-3.5 text-rose-600" />} confirmLabel="Delete?" className="btn-ghost h-7 px-1.5 text-xs" onConfirm={() => deleteOutlet.mutate(o.outletId)} />
                          </div>
                        </div>
                        <ul className="mt-2 space-y-1.5">
                          {o.connectedDevices.map((c) => {
                            const d = devicesById.get(c.deviceId);
                            return (
                              <li key={c.connectionId} className="flex items-center justify-between gap-2 rounded-lg bg-slate-50 px-2.5 py-1.5">
                                <button className="min-w-0 text-left" onClick={() => d && setDeviceModal({ device: d })}>
                                  <span className="block truncate text-sm">{c.deviceName}</span>
                                  <span className="block text-[11px] text-slate-500">
                                    {d ? `${fmtNum(d.ratedPowerW)} W${d.energyClass ? ` · ${d.energyClass}` : ""}` : ""}
                                    {c.detection === "PowerSignature" && " · detected"}
                                  </span>
                                </button>
                                <button className="btn-ghost h-7 shrink-0 px-1.5 text-xs" title="Unplug" onClick={() => unplug.mutate(c.deviceId)}><Unplug className="h-3.5 w-3.5" /></button>
                              </li>
                            );
                          })}
                          {o.isActive && (o.outletType === "LightingCircuit" || o.connectedDevices.length === 0) && (
                            <li>
                              <button className="flex w-full items-center justify-center gap-1.5 rounded-lg border border-dashed border-slate-300 py-1.5 text-xs text-slate-500 hover:border-brand-400 hover:text-brand-700" onClick={() => setDeviceModal({ device: null, outletId: o.outletId })}>
                                <PlugZap className="h-3.5 w-3.5" /> Add appliance here
                              </button>
                            </li>
                          )}
                        </ul>
                      </li>
                    ))}
                  </ul>
                )}
                <p className="mt-5 text-xs text-slate-400">
                  Unknown loads on free outlets show up under <Link className="text-brand-700 hover:underline" to="/detection">Device detection</Link>.
                </p>
              </>
            )}
          </aside>
        </div>
      )}

      <RoomFormModal
        open={!!roomModal}
        room={roomModal?.room}
        defaults={{ roomName: "", roomType: "LivingRoom", floorNo: 0, ...findFreeSpot(roomList.map((r) => layout[r.roomId] ?? r).map((r) => ({ posX: Number(r.posX), posY: Number(r.posY), width: Number(r.width), height: Number(r.height) }))) }}
        busy={saveRoom.isPending}
        error={errorText(saveRoom.error)}
        onClose={() => { setRoomModal(null); saveRoom.reset(); }}
        onSave={(body) => saveRoom.mutate(roomModal?.room ? { ...body, ...(layout[roomModal.room.roomId] ?? {}) } : body)}
      />
      <OutletFormModal
        open={!!outletModal}
        outlet={outletModal?.outlet}
        roomName={selectedRoom?.roomName ?? ""}
        busy={saveOutlet.isPending}
        error={errorText(saveOutlet.error)}
        onClose={() => { setOutletModal(null); saveOutlet.reset(); }}
        onSave={(body) => saveOutlet.mutate(body)}
      />
      <DeviceFormModal
        open={!!deviceModal}
        device={deviceModal?.device}
        outlets={outletList}
        defaultOutletId={deviceModal?.outletId}
        busy={createDevice.isPending || updateDevice.isPending}
        error={errorText(createDevice.error ?? updateDevice.error)}
        onClose={() => { setDeviceModal(null); createDevice.reset(); updateDevice.reset(); }}
        onCreate={(body) => createDevice.mutate(body)}
        onUpdate={(id, body) => updateDevice.mutate({ id, body })}
      />
    </>
  );
}

function DeviceRow({ device, onEdit, onDelete, children }: { device: Device; onEdit: () => void; onDelete: () => void; children: React.ReactNode }) {
  return (
    <li className="flex flex-wrap items-center justify-between gap-3 py-2.5">
      <button className="min-w-0 text-left" onClick={onEdit}>
        <span className="block text-sm font-medium">{device.deviceName}</span>
        <span className="block text-xs text-slate-500">
          {device.categoryName} · {fmtNum(device.ratedPowerW)} W{device.energyClass ? ` · ${device.energyClass}` : ""}{device.isPortable ? " · portable" : ""}
        </span>
      </button>
      <div className="flex items-center gap-1">
        {children}
        <ConfirmButton label={<Trash2 className="h-4 w-4 text-rose-600" />} confirmLabel="Delete?" className="btn-ghost h-8 px-2 text-xs" onConfirm={onDelete} />
      </div>
    </li>
  );
}
