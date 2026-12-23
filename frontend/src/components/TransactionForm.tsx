import { useState, type FormEvent } from 'react';
import type { Category, CategoryType, Transaction, TransactionInput } from '../types';
import { today } from '../utils/format';

interface Props {
  categories: Category[];
  /**
   * Movimiento a editar, o null para crear uno nuevo.
   * El padre debe pasar key={editing?.id ?? 'new'} para que el formulario se reinicie al cambiar de modo.
   */
  editing: Transaction | null;
  /** Debe lanzar un error si la operacion falla, para que el formulario conserve los datos. */
  onSubmit: (input: TransactionInput) => Promise<void>;
  onCancel: () => void;
}

export function TransactionForm({ categories, editing, onSubmit, onCancel }: Props) {
  const [type, setType] = useState<CategoryType>(editing?.type ?? 'Expense');
  const [amount, setAmount] = useState(editing ? String(editing.amount) : '');
  const [date, setDate] = useState(editing?.date ?? today());
  const [description, setDescription] = useState(editing?.description ?? '');
  const [selectedCategoryId, setSelectedCategoryId] = useState(editing?.categoryId ?? 0);
  const [saving, setSaving] = useState(false);

  const options = categories.filter((c) => c.type === type);
  // Si la categoria elegida no corresponde al tipo actual, se usa la primera disponible (derivado, sin efectos)
  const categoryId = options.some((c) => c.id === selectedCategoryId) ? selectedCategoryId : (options[0]?.id ?? 0);

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setSaving(true);
    try {
      await onSubmit({ amount: Number(amount), date, description: description.trim(), categoryId });
      if (!editing) {
        setAmount('');
        setDescription('');
      }
    } catch {
      // El componente padre muestra el error; se conservan los datos para corregirlos
    } finally {
      setSaving(false);
    }
  }

  const title = editing ? 'Editar movimiento' : 'Nuevo movimiento';

  return (
    <form className="card tx-form" onSubmit={handleSubmit} aria-label={title}>
      <h2>{title}</h2>
      <div className="segmented" role="radiogroup" aria-label="Tipo">
        <button type="button" role="radio" aria-checked={type === 'Expense'} className={type === 'Expense' ? 'active' : ''} onClick={() => setType('Expense')}>Gasto</button>
        <button type="button" role="radio" aria-checked={type === 'Income'} className={type === 'Income' ? 'active' : ''} onClick={() => setType('Income')}>Ingreso</button>
      </div>
      <div className="form-row">
        <label>
          Monto (S/)
          <input type="number" inputMode="decimal" min="0.01" max="1000000000" step="0.01" value={amount} onChange={(e) => setAmount(e.target.value)} required />
        </label>
        <label>
          Fecha
          <input type="date" value={date} onChange={(e) => setDate(e.target.value)} required />
        </label>
      </div>
      <label>
        Categoria
        <select value={categoryId} onChange={(e) => setSelectedCategoryId(Number(e.target.value))} required>
          {options.length === 0 && <option value={0}>No hay categorias de este tipo</option>}
          {options.map((c) => (
            <option key={c.id} value={c.id}>{c.name}</option>
          ))}
        </select>
      </label>
      <label>
        Descripcion (opcional)
        <input value={description} onChange={(e) => setDescription(e.target.value)} maxLength={200} placeholder="Ej. Mercado de la semana" />
      </label>
      <div className="form-actions">
        {editing && <button type="button" className="btn btn-ghost" onClick={onCancel}>Cancelar</button>}
        <button type="submit" className="btn btn-primary" disabled={saving || !categoryId}>
          {saving ? 'Guardando...' : editing ? 'Guardar cambios' : 'Agregar'}
        </button>
      </div>
    </form>
  );
}
