import { useEffect, useState, type FormEvent } from 'react';
import type { Category, CategoryType, Transaction, TransactionInput } from '../types';
import { today } from '../utils/format';

interface Props {
  categories: Category[];
  editing: Transaction | null;
  onSubmit: (input: TransactionInput) => Promise<void>;
  onCancel: () => void;
}

export function TransactionForm({ categories, editing, onSubmit, onCancel }: Props) {
  const [type, setType] = useState<CategoryType>('Expense');
  const [amount, setAmount] = useState('');
  const [date, setDate] = useState(today());
  const [description, setDescription] = useState('');
  const [categoryId, setCategoryId] = useState<number>(0);
  const [saving, setSaving] = useState(false);

  const options = categories.filter((c) => c.type === type);

  // Carga los datos del movimiento que se esta editando
  useEffect(() => {
    if (editing) {
      setType(editing.type);
      setAmount(String(editing.amount));
      setDate(editing.date);
      setDescription(editing.description ?? '');
      setCategoryId(editing.categoryId);
    }
  }, [editing]);

  // Si cambia el tipo y la categoria elegida ya no aplica, selecciona la primera disponible
  useEffect(() => {
    if (!options.some((c) => c.id === categoryId)) setCategoryId(options[0]?.id ?? 0);
  }, [type, options, categoryId]);

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setSaving(true);
    try {
      await onSubmit({ amount: Number(amount), date, description: description.trim(), categoryId });
      if (!editing) {
        setAmount('');
        setDescription('');
      }
    } finally {
      setSaving(false);
    }
  }

  return (
    <form className="card tx-form" onSubmit={handleSubmit}>
      <h2>{editing ? 'Editar movimiento' : 'Nuevo movimiento'}</h2>
      <div className="segmented" role="radiogroup" aria-label="Tipo">
        <button type="button" role="radio" aria-checked={type === 'Expense'} className={type === 'Expense' ? 'active' : ''} onClick={() => setType('Expense')}>Gasto</button>
        <button type="button" role="radio" aria-checked={type === 'Income'} className={type === 'Income' ? 'active' : ''} onClick={() => setType('Income')}>Ingreso</button>
      </div>
      <div className="form-row">
        <label>
          Monto (S/)
          <input type="number" min="0.01" step="0.01" value={amount} onChange={(e) => setAmount(e.target.value)} required />
        </label>
        <label>
          Fecha
          <input type="date" value={date} onChange={(e) => setDate(e.target.value)} required />
        </label>
      </div>
      <label>
        Categoria
        <select value={categoryId} onChange={(e) => setCategoryId(Number(e.target.value))} required>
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
        <button className="btn btn-primary" disabled={saving || !categoryId}>{saving ? 'Guardando...' : editing ? 'Guardar cambios' : 'Agregar'}</button>
      </div>
    </form>
  );
}
