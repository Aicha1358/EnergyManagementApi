import { Baby, Bath, Bed, Briefcase, CookingPot, DoorOpen, Home, Sofa, type LucideIcon } from "lucide-react";
import type { RoomType } from "../../api/types";

export const roomTypes: RoomType[] = ["LivingRoom", "Kitchen", "Bedroom", "Bathroom", "ChildRoom", "Hall", "Office", "Other"];

export const roomIcon: Record<RoomType, LucideIcon> = {
  LivingRoom: Sofa,
  Kitchen: CookingPot,
  Bedroom: Bed,
  Bathroom: Bath,
  ChildRoom: Baby,
  Hall: DoorOpen,
  Office: Briefcase,
  Other: Home,
};

/** Soft fill per room type for the editable plan. */
export const roomTint: Record<RoomType, string> = {
  LivingRoom: "#ecfdf5",
  Kitchen: "#fff7ed",
  Bedroom: "#eef2ff",
  Bathroom: "#ecfeff",
  ChildRoom: "#fdf2f8",
  Hall: "#f8fafc",
  Office: "#f5f3ff",
  Other: "#f1f5f9",
};

/** Heat colour for an intensity between 0 (least used room) and 1 (most used). */
export function heatColor(intensity: number) {
  const stops: [number, [number, number, number]][] = [
    [0, [209, 250, 229]],
    [0.35, [253, 230, 138]],
    [0.7, [251, 146, 60]],
    [1, [220, 38, 38]],
  ];
  const t = Math.min(1, Math.max(0, intensity));
  const i = Math.max(0, stops.findIndex(([at]) => at >= t) - 1);
  const [a, ca] = stops[i];
  const [b, cb] = stops[Math.min(i + 1, stops.length - 1)];
  const f = b === a ? 0 : (t - a) / (b - a);
  const mix = ca.map((c, k) => Math.round(c + (cb[k] - c) * f));
  return `rgb(${mix[0]}, ${mix[1]}, ${mix[2]})`;
}
