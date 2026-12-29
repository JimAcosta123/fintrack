import { useCallback, useState } from 'react';
import {
  categoriesApi, errorMessage, exportApi, saveBlob, transactionsApi, type ExportFilters, type ExportFormat, type TransactionFilters,
} from '../api/client';
import { ConfirmDialog } from '../components/ConfirmDialog';
import { ExportButtons } from '../components/ExportButtons';
import { MonthPicker } from '../components/MonthPicker';
import { TransactionForm } from '../components/TransactionForm';
import { TransactionTable } from '../components/TransactionTable';
import { useDebouncedValue } from '../hooks/useDebouncedValue';
import { useFetch } from '../hooks/useFetch';
import type { CategoryType, Transaction, TransactionInput } from '../types';
import { currentMonth } from '../utils/format';

const PAGE_SIZE = 10;

export function Transactions() {
  const [month, setMonth] = useState(currentMonth);
  const [type, setType] = useState<CategoryType | ''>('');
  const [categoryId, setCategoryId] = useState(0);
  const [search, setSearch] = useState('');
  const debouncedSearch = useDebouncedValue(search.trim());
  const [reloadKey, setReloadKey] = useState(0);
  const [editing, setEditing] = useState<Transaction | null>(null);
  const [pendingDelete, setPendingDelete] = useState<Transaction | null>(null);
  const [actionError, setActionError] = useState('');

  // La pagina se guarda junto con los filtros: si estos cambian, se vuelve a la 1 sin efectos extra
  const filters: TransactionFilters = {
    month,
    type: type || undefined,
    categoryId: categoryId || undefined,
    search: debouncedSearch || undefined,
    pageSize: PAGE_SIZE,
  };
  const filtersKey = JSON.stringify(filters);
  const [pageState, setPageState] = useState({ filtersKey, page: 1 });
  const page = pageState.filtersKey === filtersKey ? pageState.page : 1;
  const setPage = (p: number) => setPageState({ filtersKey, page: p });

  const categories = useFetch('categories', () => categoriesApi.list());
  const list = useFetch(`${filtersKey}|${page}|${reloadKey}`, (signal) => transactionsApi.list({ ...filters, page }, signal));
  const data = list.data;
  const reload = () => setReloadKey((k) => k + 1);

  async function handleSubmit(input: TransactionInput) {
    setActionError('');
    try {
      if (editing) {
        await transactionsApi.update(editing.id, input);
        setEditing(null);
      } else {
        await transactionsApi.create(input);
      }
      reload();
    } catch (err) {
      setActionError(errorMessage(err));
      throw err; // el formulario conserva los datos para corregirlos
    }
  }

  // Exporta con los mismos filtros que se ven en pantalla (mes, tipo, categoria y busqueda), sin paginar
  async function handleExport(format: ExportFormat) {
    setActionError('');
    const exportFilters: ExportFilters = {
      month: filters.month, type: filters.type, categoryId: filters.categoryId, search: filters.search,
    };
    try {
      const { blob, filename } = await exportApi.download(format, exportFilters);
      saveBlob(blob, filename);
    } catch (err) {
      setActionError(errorMessage(err));
      throw err;
    }
  }

  async function confirmDelete() {
    if (!pendingDelete) return;
    try {
      await transactionsApi.remove(pendingDelete.id);
      if (editing?.id === pendingDelete.id) setEditing(null);
      // Si era el unico elemento de la pagina, retrocede una
      if (data && data.items.length === 1 && page > 1) setPage(page - 1);
      reload();
    } catch (err) {
      setActionError(errorMessage(err));
    } finally {
      setPendingDelete(null);
    }
  }

  const allCategories = categories.data ?? [];
  const visibleCategories = type ? allCategories.filter((c) => c.type === type) : allCategories;
  const closeDialog = useCallback(() => setPendingDelete(null), []);
  const error = actionError || list.error || categories.error;

  return (
    <>
      <div className="page-header">
        <h1>Movimientos</h1>
        <div className="filters">
          <MonthPicker value={month} onChange={setMonth} />
          <label>
            Tipo
            <select value={type} onChange={(e) => { setType(e.target.value as CategoryType | ''); setCategoryId(0); }}>
              <option value="">Todos</option>
              <option value="Income">Ingresos</option>
              <option value="Expense">Gastos</option>
            </select>
          </label>
          <label>
            Categoria
            <select value={categoryId} onChange={(e) => setCategoryId(Number(e.target.value))}>
              <option value={0}>Todas</option>
              {visibleCategories.map((c) => (
                <option key={c.id} value={c.id}>{c.name}</option>
              ))}
            </select>
          </label>
          <label>
            Buscar
            <input type="search" value={search} onChange={(e) => setSearch(e.target.value)} placeholder="En la descripcion" maxLength={100} />
          </label>
        </div>
      </div>

      {error && <p className="error" role="alert">{error}</p>}

      <div className="tx-layout">
        <TransactionForm
          key={editing?.id ?? 'new'}
          categories={allCategories}
          editing={editing}
          onSubmit={handleSubmit}
          onCancel={() => setEditing(null)}
        />

        <section className="card" aria-busy={list.loading}>
          <div className="section-header">
            <h2>Listado {data ? `(${data.totalItems})` : ''}</h2>
            <ExportButtons onExport={handleExport} disabled={!data || data.totalItems === 0 || list.loading} />
          </div>
          {!data && list.loading && <p className="muted empty">Cargando movimientos...</p>}
          {data && (
            <div className={list.loading ? 'is-loading' : undefined}>
              <TransactionTable items={data.items} onEdit={setEditing} onDelete={setPendingDelete} />
            </div>
          )}
          {data && data.totalPages > 1 && (
            <nav className="pagination" aria-label="Paginacion">
              <button className="btn btn-ghost btn-sm" disabled={page <= 1 || list.loading} onClick={() => setPage(page - 1)}>Anterior</button>
              <span className="muted">Pagina {data.page} de {data.totalPages}</span>
              <button className="btn btn-ghost btn-sm" disabled={page >= data.totalPages || list.loading} onClick={() => setPage(page + 1)}>Siguiente</button>
            </nav>
          )}
        </section>
      </div>

      {pendingDelete && (
        <ConfirmDialog title="Eliminar movimiento" onConfirm={confirmDelete} onCancel={closeDialog}>
          <p>Se eliminara "{pendingDelete.description || pendingDelete.categoryName}". Esta accion no se puede deshacer.</p>
        </ConfirmDialog>
      )}
    </>
  );
}
