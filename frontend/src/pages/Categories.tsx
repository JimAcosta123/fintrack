import { useCallback, useState, type FormEvent } from 'react';
import { categoriesApi, errorMessage } from '../api/client';
import { ConfirmDialog } from '../components/ConfirmDialog';
import { useFetch } from '../hooks/useFetch';
import type { Category, CategoryType } from '../types';

const TYPE_LABEL: Record<CategoryType, string> = { Income: 'Ingresos', Expense: 'Gastos' };

export function Categories() {
  const [reloadKey, setReloadKey] = useState(0);
  const { data: categories, error: loadError } = useFetch(`categories|${reloadKey}`, () => categoriesApi.list());
  const [name, setName] = useState('');
  const [type, setType] = useState<CategoryType>('Expense');
  const [saving, setSaving] = useState(false);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [editName, setEditName] = useState('');
  const [pendingDelete, setPendingDelete] = useState<Category | null>(null);
  const [actionError, setError] = useState('');
  const error = actionError || loadError;

  const load = () => setReloadKey((k) => k + 1);

  async function handleCreate(e: FormEvent) {
    e.preventDefault();
    setError('');
    setSaving(true);
    try {
      await categoriesApi.create({ name: name.trim(), type });
      setName('');
      load();
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setSaving(false);
    }
  }

  async function handleRename(category: Category) {
    const newName = editName.trim();
    if (!newName || newName === category.name) {
      setEditingId(null);
      return;
    }
    setError('');
    try {
      await categoriesApi.update(category.id, { name: newName, type: category.type });
      setEditingId(null);
      load();
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  async function confirmDelete() {
    if (!pendingDelete) return;
    try {
      await categoriesApi.remove(pendingDelete.id);
      load();
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setPendingDelete(null);
    }
  }

  const closeDialog = useCallback(() => setPendingDelete(null), []);

  return (
    <>
      <div className="page-header">
        <h1>Categorias</h1>
      </div>

      {error && <p className="error" role="alert">{error}</p>}

      <div className="tx-layout">
        <form className="card tx-form" onSubmit={handleCreate} aria-label="Nueva categoria">
          <h2>Nueva categoria</h2>
          <div className="segmented" role="radiogroup" aria-label="Tipo">
            <button type="button" role="radio" aria-checked={type === 'Expense'} className={type === 'Expense' ? 'active' : ''} onClick={() => setType('Expense')}>Gasto</button>
            <button type="button" role="radio" aria-checked={type === 'Income'} className={type === 'Income' ? 'active' : ''} onClick={() => setType('Income')}>Ingreso</button>
          </div>
          <label>
            Nombre
            <input value={name} onChange={(e) => setName(e.target.value)} required maxLength={60} placeholder="Ej. Mascotas" />
          </label>
          <div className="form-actions">
            <button type="submit" className="btn btn-primary" disabled={saving || !name.trim()}>{saving ? 'Guardando...' : 'Agregar'}</button>
          </div>
        </form>

        <div className="stack">
          {!categories && <p className="muted empty">Cargando categorias...</p>}
          {categories &&
            (['Income', 'Expense'] as const).map((t) => {
              const items = categories.filter((c) => c.type === t);
              return (
                <section className="card" key={t}>
                  <h2>{TYPE_LABEL[t]} ({items.length})</h2>
                  {items.length === 0 ? (
                    <p className="muted empty">Sin categorias de este tipo.</p>
                  ) : (
                    <ul className="category-list">
                      {items.map((c) => (
                        <li key={c.id}>
                          {editingId === c.id ? (
                            <form
                              className="inline-edit"
                              onSubmit={(e) => {
                                e.preventDefault();
                                handleRename(c);
                              }}
                            >
                              <input
                                aria-label={`Nuevo nombre para ${c.name}`}
                                value={editName}
                                onChange={(e) => setEditName(e.target.value)}
                                onKeyDown={(e) => e.key === 'Escape' && setEditingId(null)}
                                maxLength={60}
                                autoFocus
                                required
                              />
                              <button type="submit" className="btn btn-primary btn-sm">Guardar</button>
                              <button type="button" className="btn btn-ghost btn-sm" onClick={() => setEditingId(null)}>Cancelar</button>
                            </form>
                          ) : (
                            <>
                              <span className={`chip ${t === 'Income' ? 'chip-income' : 'chip-expense'}`}>{c.name}</span>
                              <span className="muted">
                                {c.transactionCount} {c.transactionCount === 1 ? 'movimiento' : 'movimientos'}
                              </span>
                              <span className="actions">
                                <button className="btn btn-ghost btn-sm" onClick={() => { setEditingId(c.id); setEditName(c.name); }}>
                                  Renombrar
                                </button>
                                <button
                                  className="btn btn-danger btn-sm"
                                  onClick={() => setPendingDelete(c)}
                                  disabled={c.transactionCount > 0}
                                  title={c.transactionCount > 0 ? 'Tiene movimientos: eliminalos o reasignalos primero' : undefined}
                                >
                                  Eliminar
                                </button>
                              </span>
                            </>
                          )}
                        </li>
                      ))}
                    </ul>
                  )}
                </section>
              );
            })}
        </div>
      </div>

      {pendingDelete && (
        <ConfirmDialog title="Eliminar categoria" onConfirm={confirmDelete} onCancel={closeDialog}>
          <p>Se eliminara la categoria "{pendingDelete.name}".</p>
        </ConfirmDialog>
      )}
    </>
  );
}
