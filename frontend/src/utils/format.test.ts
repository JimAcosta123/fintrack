import { formatCurrency, formatDate, formatMonthLabel } from './format';

describe('formatCurrency', () => {
  it('formatea en soles con dos decimales', () => {
    expect(formatCurrency(1234.5)).toBe('S/ 1,234.50');
    expect(formatCurrency(0)).toBe('S/ 0.00');
  });
});

describe('formatDate', () => {
  it('convierte yyyy-MM-dd a dd/MM/yyyy', () => {
    expect(formatDate('2026-11-05')).toBe('05/11/2026');
  });
});

describe('formatMonthLabel', () => {
  it('muestra mes abreviado y anio', () => {
    expect(formatMonthLabel('2026-11')).toMatch(/nov/i);
    expect(formatMonthLabel('2026-11')).toContain('2026');
  });
});
