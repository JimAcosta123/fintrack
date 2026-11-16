import { render, screen } from '@testing-library/react';
import { SummaryCards } from './SummaryCards';

describe('SummaryCards', () => {
  it('muestra ingresos, gastos y balance formateados', () => {
    render(<SummaryCards totalIncome={3000} totalExpense={1250.5} balance={1749.5} />);

    expect(screen.getByText('Ingresos')).toBeInTheDocument();
    expect(screen.getByText('S/ 3,000.00')).toBeInTheDocument();
    expect(screen.getByText('S/ 1,250.50')).toBeInTheDocument();
    expect(screen.getByText('S/ 1,749.50')).toHaveClass('income');
  });

  it('marca el balance negativo como gasto', () => {
    render(<SummaryCards totalIncome={100} totalExpense={300} balance={-200} />);

    expect(screen.getByText('-S/ 200.00')).toHaveClass('expense');
  });
});
