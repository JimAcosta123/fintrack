import type { Transaction } from '../types';
import { formatCurrency, formatDate } from '../utils/format';

interface Props {
  items: Transaction[];
  onEdit: (t: Transaction) => void;
  onDelete: (t: Transaction) => void;
}

export function TransactionTable({ items, onEdit, onDelete }: Props) {
  if (items.length === 0) return <p className="muted empty">No hay movimientos con estos filtros.</p>;

  return (
    <div className="table-wrap">
      <table>
        <thead>
          <tr>
            <th>Fecha</th>
            <th>Descripcion</th>
            <th>Categoria</th>
            <th className="num">Monto</th>
            <th aria-label="Acciones"></th>
          </tr>
        </thead>
        <tbody>
          {items.map((t) => (
            <tr key={t.id}>
              <td>{formatDate(t.date)}</td>
              <td>{t.description || <span className="muted">-</span>}</td>
              <td><span className={`chip ${t.type === 'Income' ? 'chip-income' : 'chip-expense'}`}>{t.categoryName}</span></td>
              <td className={`num amount ${t.type === 'Income' ? 'income' : 'expense'}`}>
                {t.type === 'Income' ? '+' : '-'}{formatCurrency(t.amount)}
              </td>
              <td className="actions">
                <button className="btn btn-ghost btn-sm" onClick={() => onEdit(t)}>Editar</button>
                <button className="btn btn-danger btn-sm" onClick={() => onDelete(t)}>Eliminar</button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
