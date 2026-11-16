import { Bar, BarChart, Cell, Legend, Pie, PieChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import type { CategoryTotal, MonthTotal } from '../types';
import { formatCurrency, formatMonthLabel } from '../utils/format';

const PALETTE = ['#2563eb', '#f59e0b', '#10b981', '#ef4444', '#8b5cf6', '#14b8a6', '#f97316', '#64748b'];

export function ExpensesByCategoryChart({ data }: { data: CategoryTotal[] }) {
  const expenses = data.filter((c) => c.type === 'Expense');
  if (expenses.length === 0) return <p className="muted empty">Sin gastos registrados este mes.</p>;

  return (
    <ResponsiveContainer width="100%" height={280}>
      <PieChart>
        <Pie data={expenses} dataKey="total" nameKey="name" innerRadius={60} outerRadius={100} paddingAngle={2}>
          {expenses.map((entry, i) => (
            <Cell key={entry.categoryId} fill={PALETTE[i % PALETTE.length]} />
          ))}
        </Pie>
        <Tooltip formatter={(value) => formatCurrency(Number(value))} />
        <Legend />
      </PieChart>
    </ResponsiveContainer>
  );
}

export function MonthlyTrendChart({ data }: { data: MonthTotal[] }) {
  const rows = data.map((m) => ({ ...m, label: formatMonthLabel(m.month) }));

  return (
    <ResponsiveContainer width="100%" height={280}>
      <BarChart data={rows} margin={{ top: 8, right: 8, left: 8, bottom: 0 }}>
        <XAxis dataKey="label" tick={{ fontSize: 12 }} />
        <YAxis tick={{ fontSize: 12 }} width={70} tickFormatter={(v) => formatCurrency(Number(v)).replace('.00', '')} />
        <Tooltip formatter={(value) => formatCurrency(Number(value))} />
        <Legend />
        <Bar dataKey="income" name="Ingresos" fill="#10b981" radius={[4, 4, 0, 0]} />
        <Bar dataKey="expense" name="Gastos" fill="#ef4444" radius={[4, 4, 0, 0]} />
      </BarChart>
    </ResponsiveContainer>
  );
}
