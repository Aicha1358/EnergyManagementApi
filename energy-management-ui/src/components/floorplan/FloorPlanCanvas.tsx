import { useRef, type ReactNode } from "react";
import type { RoomRect } from "../../api/types";

/**
 * The house plan as a 100 x 100 grid (positions and sizes are percentages, as stored by the API).
 * In edit mode rooms can be dragged and resized from the bottom-right corner, snapping to 1%.
 */
export interface PlanRoom extends RoomRect {
  id: number;
  fill: string;
  content: ReactNode;
}

const MIN_SIZE = 5;
const snap = (v: number) => Math.round(v);

export function FloorPlanCanvas({ rooms, selectedId, onSelect, editable, onChange, footer }: {
  rooms: PlanRoom[];
  selectedId?: number | null;
  onSelect?: (id: number | null) => void;
  editable?: boolean;
  onChange?: (id: number, rect: RoomRect) => void;
  footer?: ReactNode;
}) {
  const ref = useRef<HTMLDivElement>(null);

  function startDrag(e: React.PointerEvent, room: PlanRoom, mode: "move" | "resize") {
    if (!editable || !ref.current) return;
    e.preventDefault();
    e.stopPropagation();
    onSelect?.(room.id);
    const box = ref.current.getBoundingClientRect();
    const startX = e.clientX;
    const startY = e.clientY;
    const origin = { ...room };

    const move = (ev: PointerEvent) => {
      const dx = ((ev.clientX - startX) / box.width) * 100;
      const dy = ((ev.clientY - startY) / box.height) * 100;
      if (mode === "move") {
        onChange?.(room.id, {
          posX: snap(Math.min(100 - origin.width, Math.max(0, origin.posX + dx))),
          posY: snap(Math.min(100 - origin.height, Math.max(0, origin.posY + dy))),
          width: origin.width,
          height: origin.height,
        });
      } else {
        onChange?.(room.id, {
          posX: origin.posX,
          posY: origin.posY,
          width: snap(Math.min(100 - origin.posX, Math.max(MIN_SIZE, origin.width + dx))),
          height: snap(Math.min(100 - origin.posY, Math.max(MIN_SIZE, origin.height + dy))),
        });
      }
    };
    const up = () => {
      window.removeEventListener("pointermove", move);
      window.removeEventListener("pointerup", up);
    };
    window.addEventListener("pointermove", move);
    window.addEventListener("pointerup", up);
  }

  return (
    <div className="card p-3">
      <div
        ref={ref}
        className="relative aspect-[16/10] w-full select-none overflow-hidden rounded-xl border border-slate-200 bg-white"
        style={{
          backgroundImage:
            "linear-gradient(#f1f5f9 1px, transparent 1px), linear-gradient(90deg, #f1f5f9 1px, transparent 1px)",
          backgroundSize: "5% 8%",
        }}
        onPointerDown={() => onSelect?.(null)}
      >
        {rooms.map((room) => {
          const selected = room.id === selectedId;
          return (
            <div
              key={room.id}
              className={`absolute overflow-hidden rounded-lg border-2 transition-shadow ${
                selected ? "z-10 border-brand-600 shadow-lg ring-4 ring-brand-500/20" : "border-slate-300 hover:border-slate-400"
              } ${editable ? "cursor-move" : "cursor-pointer"}`}
              style={{ left: `${room.posX}%`, top: `${room.posY}%`, width: `${room.width}%`, height: `${room.height}%`, background: room.fill }}
              onPointerDown={(e) => (editable ? startDrag(e, room, "move") : (e.stopPropagation(), onSelect?.(room.id)))}
            >
              <div className="flex h-full w-full flex-col items-center justify-center p-1.5 text-center">{room.content}</div>
              {editable && selected && (
                <div
                  className="absolute bottom-0 right-0 h-4 w-4 cursor-se-resize rounded-tl bg-brand-600"
                  onPointerDown={(e) => startDrag(e, room, "resize")}
                  title="Drag to resize"
                />
              )}
            </div>
          );
        })}
      </div>
      {footer && <div className="mt-3">{footer}</div>}
    </div>
  );
}

/** First free spot for a new room of the given size, scanning the grid in 5% steps. */
export function findFreeSpot(existing: RoomRect[], width = 25, height = 30): RoomRect {
  const overlaps = (r: RoomRect) =>
    existing.some((e) => r.posX < e.posX + e.width && r.posX + r.width > e.posX && r.posY < e.posY + e.height && r.posY + r.height > e.posY);
  for (let y = 0; y + height <= 100; y += 5) {
    for (let x = 0; x + width <= 100; x += 5) {
      const candidate = { posX: x, posY: y, width, height };
      if (!overlaps(candidate)) return candidate;
    }
  }
  return { posX: 0, posY: 0, width: 20, height: 20 };
}
