import { useCallback, useState, type FormEvent } from 'react';
import { budgetsApi, categoriesApi, errorMessage } from '../api/client';
import { BudgetBar } from '../components/BudgetBar';
import { ConfirmDialog } from '../components/ConfirmDialog';
import { MonthPicker } from '../components/MonthPicker';
import { useFetch } from '../hooks/useFetch';
import type { Budget, Category } from '../types';
import { currentMonth, formatCurrency } from '../utils/format';

/** Campo de monto + boton, usado para definir o editar un limite. */
function AmountForm({ initial, label, submitLabel, onSave, onCancel }: {
  initial?: number;
  label: string;
  submitLabel: string;
  onSave: (amount: number) => Promise<void>;
  onCancel?: () => void;
}) {
  const [value, setValue] = useState(initial ? String(initial) : '');
  const [saving, setSaving] = useState(false);

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setSaving(true);
    try {
      await onSave(Number(value));
      setValue('');
    } catch {
      // El error lo muestra la pagina; se conserva el valor para corregirlo
    } finally {
      setSaving(false);
    }
  }

  return (
    <form className="inline-edit" onSubmit={handleSubmit}>
      <input
        type="number" inputMode="decimal" min="0.01" max="1000000000" step="0.01"
        aria-label={label} placeholder="Limite mensual (S/)"
        value={value} onChange={(e) => setValue(e.target.value)} required
        onKeyDown={(e) => e.key === 'Escape' && onCancel?.()}
      />
      <button type="submit" className="btn btn-primary btn-sm" disabled={saving || !value}>{saving ? 'Guardando...' : submitLabel}</button>
      {onCancel && <button type="button" className="btn btn-ghost btn-sm" onClick={onCancel}>Cancelar</button>}
    </form>
  );
}

export function Budgets() {
  const [month, setMonth] = useState(currentMonth);
  const [reloadKey, setReloadKey] = useState(0);
  const overview = useFetch(`budgets|${month}|${reloadKey}`, (signal) => budgetsApi.overview(month, signal));
  const categories = useFetch(`categories|${reloadKey}`, () => categoriesApi.list());
  const [editingId, setEditingId] = useState<number | null>(null);
  const [pendingRemove, setPendingRemove] = useState<Budget | null>(null);
  const [actionError, setActionError] = useState('');

  const reload = () => setReloadKey((k) => k + 1);
  const error = actionError || overview.error || categories.error;

  async function save(categoryId: number, amount: number) {
    setActionError('');
    try {
      await budgetsApi.set(categoryId, amount);
      setEditingId(null);
      reload();
    } catch (err) {
      setActionError(errorMessage(err));
      throw err;
    }
  }

  async function confirmRemove() {
    if (!pendingRemove) return;
    try {
      await budgetsApi.remove(pendingRemove.categoryId);
      reload();
    } catch (err) {
      setActionError(errorMessage(err));
    } finally {
      setPendingRemove(null);
    }
  }

  const closeDialog = useCallback(() => setPendingRemove(null), []);
  const data = overview.data;
  const budgetedIds = new Set(data?.items.map((b) => b.categoryId));
  const withoutBudget: Category[] = (categories.data ?? []).filter((c) => c.type === 'Expense' && !budgetedIds.has(c.id));

  return (
    <>
      <div className="page-header">
        <h1>Presupuestos</h1>
        <MonthPicker value={month} onChange={setMonth} />
      </div>

      {error && <p className="error" role="alert">{error}</p>}
      {!data && overview.loading && <p className="muted empty">Cargando presupuestos...</p>}

      {data && (
        <div className={overview.loading ? 'is-loading stack' : 'stack'} aria-busy={overview.loading}>
          <div className="cards-grid">
            <div className="card stat">
              <span className="stat-label">Presupuestado</span>
              <span className="stat-value">{formatCurrency(data.totalBudgeted)}</span>
            </div>
            <div className="card stat">
              <span className="stat-label">Gastado</span>
              <span className={`stat-value ${data.totalSpent > data.totalBudgeted ? 'expense' : ''}`}>{formatCurrency(data.totalSpent)}</span>
            </div>
            <div className="card stat">
              <span className="stat-label">Alertas</span>
              <span className={`stat-value ${data.exceededCount + data.warningCount > 0 ? 'expense' : 'income'}`}>
                {data.exceededCount} superados · {data.warningCount} cerca
              </span>
            </div>
          </div>

          <section className="card">
            <h2>Con presupuesto ({data.items.length})</h2>
            {data.items.length === 0 ? (
              <p className="muted empty">Aun no defines limites. Elige una categoria de abajo para empezar.</p>
            ) : (
              <ul className="budget-list">
                {data.items.map((b) => (
                  <li key={b.categoryId}>
                    <BudgetBar budget={b} />
                    {editingId === b.categoryId ? (
                      <AmountForm
                        initial={b.amount}
                        label={`Nuevo limite para ${b.categoryName}`}
                        submitLabel="Guardar"
                        onSave={(amount) => save(b.categoryId, amount)}
                        onCancel={() => setEditingId(null)}
                      />
                    ) : (
                      <div className="actions">
                        <button className="btn btn-ghost btn-sm" onClick={() => setEditingId(b.categoryId)}>Editar limite</button>
                        <button className="btn btn-danger btn-sm" onClick={() => setPendingRemove(b)}>Quitar</button>
                      </div>
                    )}
                  </li>
                ))}
              </ul>
            )}
          </section>

          {withoutBudget.length > 0 && (
            <section className="card">
              <h2>Sin presupuesto ({withoutBudget.length})</h2>
              <ul className="category-list">
                {withoutBudget.map((c) => (
                  <li key={c.id} className="budget-new">
                    <span className="chip chip-expense">{c.name}</span>
                    <AmountForm label={`Limite mensual para ${c.name}`} submitLabel="Definir" onSave={(amount) => save(c.id, amount)} />
                  </li>
                ))}
              </ul>
            </section>
          )}
        </div>
      )}

      {pendingRemove && (
        <ConfirmDialog title="Quitar presupuesto" confirmLabel="Quitar" onConfirm={confirmRemove} onCancel={closeDialog}>
          <p>La categoria "{pendingRemove.categoryName}" dejara de tener limite mensual. Sus movimientos no se borran.</p>
        </ConfirmDialog>
      )}
    </>
  );
}
