const currency = new Intl.NumberFormat('es-PE', { style: 'currency', currency: 'PEN', minimumFractionDigits: 2 });

/** Formatea un monto en soles: 1234.5 -> "S/ 1,234.50". */
export function formatCurrency(amount: number): string {
  return currency.format(amount).replace(/ /g, ' ');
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

/** Mes actual en formato yyyy-MM. */
export function currentMonth(): string {
  const now = new Date();
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}`;
}

/** Hoy en formato yyyy-MM-dd (para inputs type="date"). */
export function today(): string {
  return new Date().toISOString().slice(0, 10);
}
