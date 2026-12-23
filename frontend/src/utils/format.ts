const currency = new Intl.NumberFormat('es-PE', { style: 'currency', currency: 'PEN', minimumFractionDigits: 2 });

/** Formatea un monto en soles: 1234.5 -> "S/ 1,234.50". */
export function formatCurrency(amount: number): string {
  return currency.format(amount).replace(/\u00a0/g, ' ');
}

/** "2026-11" -> "nov 2026". */
export function formatMonthLabel(month: string): string {
  const [year, m] = month.split('-').map(Number);
  const date = new Date(year, m - 1, 1);
  return date.toLocaleDateString('es-PE', { month: 'short', year: 'numeric' }).replace('.', '');
}

/** "2026-11-05" -> "05/11/2026". */
export function formatDate(iso: string): string {
  const [y, m, d] = iso.split('-');
  return `${d}/${m}/${y}`;
}

const pad = (n: number) => String(n).padStart(2, '0');

/** Mes actual (hora local) en formato yyyy-MM. */
export function currentMonth(now: Date = new Date()): string {
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}`;
}

/**
 * Hoy en formato yyyy-MM-dd usando la hora LOCAL (para inputs type="date").
 * No se usa toISOString(): esa es UTC y en Peru (UTC-5), despues de las 7 p. m., devolveria el dia siguiente.
 */
export function today(now: Date = new Date()): string {
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`;
}
