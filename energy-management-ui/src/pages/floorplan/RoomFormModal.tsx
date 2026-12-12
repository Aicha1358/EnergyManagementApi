import { useEffect, useState, type FormEvent } from "react";
import type { Room, RoomType, SaveRoomRequest } from "../../api/types";
import { roomTypes } from "../../components/floorplan/roomStyle";
import { Banner, Field, Modal, Spinner } from "../../components/ui";
import { words } from "../../lib/format";

export function RoomFormModal({ open, room, defaults, busy, error, onClose, onSave }: {
  open: boolean;
  room?: Room | null;
  defaults: SaveRoomRequest;
  busy: boolean;
  error?: string | null;
  onClose: () => void;
  onSave: (body: SaveRoomRequest) => void;
}) {
  const [form, setForm] = useState<SaveRoomRequest>(defaults);
  useEffect(() => {
    if (open) setForm(room ? { ...room } : defaults);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, room]);

  function submit(e: FormEvent) {
    e.preventDefault();
    onSave(form);
  }

  return (
    <Modal
      open={open}
      onClose={onClose}
      title={room ? `Edit ${room.roomName}` : "Add a room"}
      footer={
        <>
          <button className="btn-secondary" onClick={onClose}>Cancel</button>
          <button className="btn-primary" form="room-form" disabled={busy}>{busy && <Spinner className="h-4 w-4 text-white" />} {room ? "Save" : "Add room"}</button>
        </>
      }
    >
      <form id="room-form" onSubmit={submit} className="grid gap-4 sm:grid-cols-2">
        {error && <div className="sm:col-span-2"><Banner>{error}</Banner></div>}
        <div className="sm:col-span-2">
          <Field label="Room name"><input className="input" required maxLength={60} value={form.roomName} onChange={(e) => setForm({ ...form, roomName: e.target.value })} placeholder="e.g. Living room" /></Field>
        </div>
        <Field label="Type">
          <select className="input" value={form.roomType} onChange={(e) => setForm({ ...form, roomType: e.target.value as RoomType })}>
            {roomTypes.map((t) => <option key={t} value={t}>{words(t)}</option>)}
          </select>
        </Field>
        <Field label="Floor" hint="0 = ground floor">
          <input className="input" type="number" min={0} max={50} value={form.floorNo} onChange={(e) => setForm({ ...form, floorNo: Number(e.target.value) })} />
        </Field>
        <p className="text-xs text-slate-400 sm:col-span-2">Position and size are set by dragging the room on the plan.</p>
      </form>
    </Modal>
  );
}
