export type CategoryType = 'Income' | 'Expense';

export interface AuthUser {
  token: string;
  name: string;
  email: string;
}

export interface Category {
  id: number;
  name: string;
  type: CategoryType;
  /** Cantidad de movimientos; una categoria solo se puede borrar si es 0. */
  transactionCount: number;
}

export interface Transaction {
  id: number;
  amount: number;
  date: string; // yyyy-MM-dd
  description: string | null;
  categoryId: number;
  categoryName: string;
  type: CategoryType;
}

export interface TransactionInput {
  amount: number;
  date: string;
  description: string;
  categoryId: number;
}

export interface Paged<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
}

export interface CategoryTotal {
  categoryId: number;
  name: string;
  type: CategoryType;
  total: number;
}

export interface MonthTotal {
  month: string; // yyyy-MM
  income: number;
  expense: number;
}

export interface Summary {
  month: string;
  totalIncome: number;
  totalExpense: number;
  balance: number;
  byCategory: CategoryTotal[];
  lastMonths: MonthTotal[];
}

export type BudgetStatus = 'Ok' | 'Warning' | 'Exceeded';

export interface Budget {
  categoryId: number;
  categoryName: string;
  /** Limite mensual. */
  amount: number;
  spent: number;
  /** Negativo si se supero el limite. */
  remaining: number;
  /** Porcentaje usado con un decimal; puede pasar de 100. */
  percentUsed: number;
  status: BudgetStatus;
}

export interface BudgetOverview {
  month: string;
  totalBudgeted: number;
  totalSpent: number;
  warningCount: number;
  exceededCount: number;
  items: Budget[];
}
