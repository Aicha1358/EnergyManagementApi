// Turkish number and date formatting used across the UI.

const tr = "tr-TR";

export const fmtKwh = (value: number | null | undefined, digits = 1) =>
  value == null ? "–" : `${value.toLocaleString(tr, { minimumFractionDigits: digits, maximumFractionDigits: digits })} kWh`;

export const fmtTl = (value: number | null | undefined, digits = 2) =>
  value == null ? "–" : `${value.toLocaleString(tr, { minimumFractionDigits: digits, maximumFractionDigits: digits })} ₺`;

export const fmtNum = (value: number | null | undefined, digits = 0) =>
  value == null ? "–" : value.toLocaleString(tr, { minimumFractionDigits: digits, maximumFractionDigits: digits });

export const fmtPercent = (value: number | null | undefined, digits = 1) =>
  value == null ? "–" : `${value.toLocaleString(tr, { minimumFractionDigits: digits, maximumFractionDigits: digits })}%`;

/** "2026-03-14" (a DateOnly) without time-zone shifts. */
export function parseDateOnly(value: string) {
  const [y, m, d] = value.slice(0, 10).split("-").map(Number);
  return new Date(y, m - 1, d);
}

export const fmtDate = (value: string) => parseDateOnly(value).toLocaleDateString("en-GB", { day: "2-digit", month: "short", year: "numeric" });
export const fmtDay = (value: string) => parseDateOnly(value).toLocaleDateString("en-GB", { day: "2-digit", month: "short" });
export const fmtDateTime = (value: string) => new Date(value).toLocaleString("en-GB", { dateStyle: "medium", timeStyle: "short" });
export const monthName = (year: number, month: number, style: "short" | "long" = "short") =>
  new Date(year, month - 1, 1).toLocaleDateString("en-GB", { month: style, year: "numeric" });

/** "NaturalGasBoiler" → "Natural gas boiler". */
export function words(pascal: string) {
  const text = pascal.replace(/(?<=[a-z])(?=[A-Z])/g, " ").toLowerCase();
  return text.charAt(0).toUpperCase() + text.slice(1);
}

export const toIsoDate = (date: Date) =>
  `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, "0")}-${String(date.getDate()).padStart(2, "0")}`;
