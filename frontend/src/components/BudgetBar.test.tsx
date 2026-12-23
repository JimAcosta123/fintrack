import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import type { Budget, BudgetOverview } from '../types';
import { BudgetAlerts } from './BudgetAlerts';
import { BudgetBar } from './BudgetBar';

const budget = (overrides: Partial<Budget>): Budget => ({
  categoryId: 1, categoryName: 'Alimentacion', amount: 500, spent: 450, remaining: 50, percentUsed: 90, status: 'Warning',
  ...overrides,
});

const overview = (items: Budget[]): BudgetOverview => ({
  month: '2026-12', totalBudgeted: 0, totalSpent: 0, warningCount: 0, exceededCount: 0, items,
});

describe('BudgetBar', () => {
  it('muestra gastado vs limite, lo que queda y el estado', () => {
    render(<BudgetBar budget={budget({})} />);

    expect(screen.getByText('S/ 450.00')).toBeInTheDocument();
    expect(screen.getByText('de S/ 500.00')).toBeInTheDocument();
    expect(screen.getByText('Quedan S/ 50.00')).toBeInTheDocument();
    expect(screen.getByText(/Cerca del limite · 90%/)).toBeInTheDocument();
    expect(screen.getByRole('progressbar')).toHaveAttribute('aria-valuenow', '90');
  });

  it('si se supera el limite muestra el exceso y la barra no pasa de 100%', () => {
    render(<BudgetBar budget={budget({ spent: 130, amount: 100, remaining: -30, percentUsed: 130, status: 'Exceeded' })} />);

    expect(screen.getByText('Excedido en S/ 30.00')).toBeInTheDocument();
    expect(screen.getByText(/Limite superado · 130%/)).toBeInTheDocument();
    expect(screen.getByRole('progressbar')).toHaveAttribute('aria-valuenow', '100');
  });
});

describe('BudgetAlerts', () => {
  const renderAlerts = (o: BudgetOverview) => render(<MemoryRouter><BudgetAlerts overview={o} /></MemoryRouter>);

  it('solo lista los presupuestos con alerta', () => {
    renderAlerts(overview([
      budget({ categoryId: 1, categoryName: 'Transporte', status: 'Exceeded', percentUsed: 130, remaining: -30 }),
      budget({ categoryId: 2, categoryName: 'Salud', status: 'Ok', percentUsed: 10, spent: 20, remaining: 180, amount: 200 }),
    ]));

    expect(screen.getByText('Transporte')).toBeInTheDocument();
    expect(screen.queryByText('Salud')).not.toBeInTheDocument();
  });

  it('avisa cuando todo esta en orden o cuando no hay presupuestos', () => {
    const { unmount } = renderAlerts(overview([budget({ status: 'Ok', percentUsed: 10 })]));
    expect(screen.getByText(/Todo en orden/)).toBeInTheDocument();
    unmount();

    renderAlerts(overview([]));
    expect(screen.getByRole('link', { name: 'Crear presupuesto' })).toHaveAttribute('href', '/presupuestos');
  });
});
