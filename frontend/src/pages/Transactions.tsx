import { useCallback, useEffect, useState } from 'react';
import { categoriesApi, errorMessage, transactionsApi } from '../api/client';
import { MonthPicker } from '../components/MonthPicker';
import { TransactionForm } from '../components/TransactionForm';
import { TransactionTable } from '../components/TransactionTable';
import type { Category, CategoryType, Paged, Transaction, TransactionInput } from '../types';
import { currentMonth } from '../utils/format';

const PAGE_SIZE = 10;

export function Transactions() {
  const [month, setMonth] = useState(currentMonth());
  const [type, setType] = useState<CategoryType | ''>('');
  const [page, setPage] = useState(1);
  const [categories, setCategories] = useState<Category[]>([]);
  const [data, setData] = useState<Paged<Transaction> | null>(null);
  const [editing, setEditing] = useState<Transaction | null>(null);
  const [pendingDelete, setPendingDelete] = useState<Transaction | null>(null);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    setError('');
    try {
      setData(await transactionsApi.list({ month, type: type || undefined, page, pageSize: PAGE_SIZE }));
    } catch (err) {
      setError(errorMessage(err));
    }
  }, [month, type, page]);

  useEffect(() => {
    categoriesApi.list().then(setCategories).catch((err) => setError(errorMessage(err)));
  }, []);

  useEffect(() => {
    load();
  }, [load]);

  async function handleSubmit(input: TransactionInput) {
    setError('');
    try {
      if (editing) {
        await transactionsApi.update(editing.id, input);
        setEditing(null);
      } else {
        await transactionsApi.create(input);
      }
      await load();
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  async function confirmDelete() {
    if (!pendingDelete) return;
    try {
      await transactionsApi.remove(pendingDelete.id);
      setPendingDelete(null);
      await load();
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  return (
    <>
      <div className="page-header">
        <h1>Movimientos</h1>
        <div className="filters">
          <MonthPicker value={month} onChange={(m) => { setMonth(m); setPage(1); }} />
          <label>
            Tipo
            <select value={type} onChange={(e) => { setType(e.target.value as CategoryType | ''); setPage(1); }}>
              <option value="">Todos</option>
              <option value="Income">Ingresos</option>
              <option value="Expense">Gastos</option>
            </select>
          </label>
        </div>
      </div>

      {error && <p className="error" role="alert">{error}</p>}

      <div className="tx-layout">
        <TransactionForm categories={categories} editing={editing} onSubmit={handleSubmit} onCancel={() => setEditing(null)} />

        <section className="card">
          <h2>Listado {data ? `(${data.totalItems})` : ''}</h2>
          {data && <TransactionTable items={data.items} onEdit={setEditing} onDelete={setPendingDelete} />}
          {data && data.totalPages > 1 && (
            <div className="pagination">
              <button className="btn btn-ghost btn-sm" disabled={page <= 1} onClick={() => setPage(page - 1)}>Anterior</button>
              <span className="muted">Pagina {data.page} de {data.totalPages}</span>
              <button className="btn btn-ghost btn-sm" disabled={page >= data.totalPages} onClick={() => setPage(page + 1)}>Siguiente</button>
            </div>
          )}
        </section>
      </div>

      {pendingDelete && (
        <div className="modal-backdrop" role="dialog" aria-modal="true" aria-labelledby="del-title">
          <div className="card modal">
            <h2 id="del-title">Eliminar movimiento</h2>
            <p>Se eliminara "{pendingDelete.description || pendingDelete.categoryName}". Esta accion no se puede deshacer.</p>
            <div className="form-actions">
              <button className="btn btn-ghost" onClick={() => setPendingDelete(null)}>Cancelar</button>
              <button className="btn btn-danger" onClick={confirmDelete}>Eliminar</button>
            </div>
          </div>
        </div>
      )}
    </>
  );
}
