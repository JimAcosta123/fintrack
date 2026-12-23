import { currentMonth, formatCurrency, formatDate, formatMonthLabel, today } from './format';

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

describe('today / currentMonth', () => {
  it('usa la fecha LOCAL, no la UTC (bug de las 7 p. m. en Peru)', () => {
    // 23 de diciembre, 23:30 hora local: en UTC ya seria 24 en zonas al oeste de Greenwich
    const lateNight = new Date(2026, 11, 23, 23, 30);
    expect(today(lateNight)).toBe('2026-12-23');
    expect(currentMonth(lateNight)).toBe('2026-12');
  });

  it('rellena mes y dia con cero', () => {
    expect(today(new Date(2026, 0, 5))).toBe('2026-01-05');
  });
});
