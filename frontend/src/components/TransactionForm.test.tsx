import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import type { Category, Transaction } from '../types';
import { TransactionForm } from './TransactionForm';

const categories: Category[] = [
  { id: 1, name: 'Salario', type: 'Income', transactionCount: 0 },
  { id: 2, name: 'Alimentacion', type: 'Expense', transactionCount: 0 },
  { id: 3, name: 'Transporte', type: 'Expense', transactionCount: 0 },
];

const editing: Transaction = {
  id: 10, amount: 45.5, date: '2026-11-03', description: 'Taxi', categoryId: 3, categoryName: 'Transporte', type: 'Expense',
};

describe('TransactionForm', () => {
  it('envia el movimiento con la primera categoria del tipo elegido y limpia el formulario', async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn().mockResolvedValue(undefined);
    render(<TransactionForm categories={categories} editing={null} onSubmit={onSubmit} onCancel={vi.fn()} />);

    await user.type(screen.getByLabelText('Monto (S/)'), '120.5');
    await user.type(screen.getByLabelText('Descripcion (opcional)'), '  Mercado  ');
    await user.click(screen.getByRole('button', { name: 'Agregar' }));

    expect(onSubmit).toHaveBeenCalledWith(expect.objectContaining({ amount: 120.5, description: 'Mercado', categoryId: 2 }));
    expect(screen.getByLabelText('Monto (S/)')).toHaveValue(null);
  });

  it('al cambiar a Ingreso solo ofrece categorias de ingreso', async () => {
    const user = userEvent.setup();
    render(<TransactionForm categories={categories} editing={null} onSubmit={vi.fn()} onCancel={vi.fn()} />);

    await user.click(screen.getByRole('radio', { name: 'Ingreso' }));

    const select = screen.getByLabelText('Categoria');
    expect(select).toHaveValue('1');
    expect(screen.queryByRole('option', { name: 'Alimentacion' })).not.toBeInTheDocument();
  });

  it('carga los datos del movimiento en edicion', () => {
    render(<TransactionForm categories={categories} editing={editing} onSubmit={vi.fn()} onCancel={vi.fn()} />);

    expect(screen.getByRole('heading', { name: 'Editar movimiento' })).toBeInTheDocument();
    expect(screen.getByLabelText('Monto (S/)')).toHaveValue(45.5);
    expect(screen.getByLabelText('Categoria')).toHaveValue('3');
    expect(screen.getByLabelText('Descripcion (opcional)')).toHaveValue('Taxi');
  });

  it('si el guardado falla conserva los datos para corregirlos', async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn().mockRejectedValue(new Error('fallo'));
    render(<TransactionForm categories={categories} editing={null} onSubmit={onSubmit} onCancel={vi.fn()} />);

    await user.type(screen.getByLabelText('Monto (S/)'), '99');
    await user.click(screen.getByRole('button', { name: 'Agregar' }));

    expect(screen.getByLabelText('Monto (S/)')).toHaveValue(99);
    expect(screen.getByRole('button', { name: 'Agregar' })).toBeEnabled();
  });
});
