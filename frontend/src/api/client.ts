import axios from 'axios';
import type {
  AuthUser, Budget, BudgetOverview, Category, CategoryType, Paged, Summary, Transaction, TransactionInput,
} from '../types';

export const STORAGE_KEY = 'fintrack.user';

/** Lee la sesion guardada; descarta datos corruptos o un token ya expirado. */
export function readStoredUser(): AuthUser | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return null;
    const user = JSON.parse(raw) as AuthUser;
    if (!user?.token || isTokenExpired(user.token)) {
      localStorage.removeItem(STORAGE_KEY);
      return null;
    }
    return user;
  } catch {
    localStorage.removeItem(STORAGE_KEY);
    return null;
  }
}

/** Lee el claim "exp" del JWT (sin validarlo: eso lo hace el servidor) para no usar sesiones vencidas. */
export function isTokenExpired(token: string, nowMs: number = Date.now()): boolean {
  try {
    const payload = token.split('.')[1];
    const json = JSON.parse(atob(payload.replace(/-/g, '+').replace(/_/g, '/'))) as { exp?: number };
    return typeof json.exp === 'number' && json.exp * 1000 <= nowMs;
  } catch {
    return true;
  }
}

export const api = axios.create({
  baseURL: import.meta.env.VITE_API_URL || '/api',
  timeout: 15_000,
});

// Adjunta el JWT guardado a cada peticion
api.interceptors.request.use((config) => {
  const user = readStoredUser();
  if (user) config.headers.Authorization = `Bearer ${user.token}`;
  return config;
});

// Si el token expiro o es invalido, cierra sesion
api.interceptors.response.use(
  (res) => res,
  (error) => {
    if (axios.isAxiosError(error) && error.response?.status === 401 && !error.config?.url?.includes('/auth/')) {
      localStorage.removeItem(STORAGE_KEY);
      window.location.assign('/login');
    }
    return Promise.reject(error);
  },
);

/** Extrae el mensaje de error que devuelve la API ({ status, message, errors? }) o uno generico. */
export function errorMessage(error: unknown): string {
  if (axios.isAxiosError(error)) {
    const data = error.response?.data as { message?: string; errors?: Record<string, string[]> } | undefined;
    if (data?.message) return data.message;
    if (data?.errors) return Object.values(data.errors).flat().join(' ');
    if (error.code === 'ECONNABORTED') return 'El servidor tardo demasiado en responder';
    if (!error.response) return 'No se pudo conectar con el servidor';
  }
  return 'Ocurrio un error inesperado';
}

export const authApi = {
  login: (email: string, password: string) => api.post<AuthUser>('/auth/login', { email, password }).then((r) => r.data),
  register: (name: string, email: string, password: string) =>
    api.post<AuthUser>('/auth/register', { name, email, password }).then((r) => r.data),
};

export interface CategoryInput {
  name: string;
  type: CategoryType;
}

export const categoriesApi = {
  list: () => api.get<Category[]>('/categories').then((r) => r.data),
  create: (input: CategoryInput) => api.post<Category>('/categories', input).then((r) => r.data),
  update: (id: number, input: CategoryInput) => api.put<Category>(`/categories/${id}`, input).then((r) => r.data),
  remove: (id: number) => api.delete(`/categories/${id}`),
};

export interface TransactionFilters {
  month?: string;
  categoryId?: number;
  type?: CategoryType;
  search?: string;
  page?: number;
  pageSize?: number;
}

export const transactionsApi = {
  list: (filters: TransactionFilters, signal?: AbortSignal) =>
    api.get<Paged<Transaction>>('/transactions', { params: filters, signal }).then((r) => r.data),
  create: (input: TransactionInput) => api.post<Transaction>('/transactions', input).then((r) => r.data),
  update: (id: number, input: TransactionInput) => api.put<Transaction>(`/transactions/${id}`, input).then((r) => r.data),
  remove: (id: number) => api.delete(`/transactions/${id}`),
};

export const budgetsApi = {
  overview: (month: string, signal?: AbortSignal) =>
    api.get<BudgetOverview>('/budgets', { params: { month }, signal }).then((r) => r.data),
  set: (categoryId: number, amount: number) => api.put<Budget>(`/budgets/${categoryId}`, { amount }).then((r) => r.data),
  remove: (categoryId: number) => api.delete(`/budgets/${categoryId}`),
};

export const summaryApi = {
  get: (month: string, signal?: AbortSignal) => api.get<Summary>('/summary', { params: { month }, signal }).then((r) => r.data),
};
