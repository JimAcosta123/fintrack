import axios from 'axios';
import type { AuthUser, Category, CategoryType, Paged, Summary, Transaction, TransactionInput } from '../types';

export const STORAGE_KEY = 'fintrack.user';

export const api = axios.create({
  baseURL: import.meta.env.VITE_API_URL || '/api',
});

// Adjunta el JWT guardado a cada peticion
api.interceptors.request.use((config) => {
  const raw = localStorage.getItem(STORAGE_KEY);
  if (raw) {
    const user = JSON.parse(raw) as AuthUser;
    config.headers.Authorization = `Bearer ${user.token}`;
  }
  return config;
});

// Si el token expiro o es invalido, cierra sesion
api.interceptors.response.use(
  (res) => res,
  (error) => {
    if (error.response?.status === 401 && !error.config?.url?.includes('/auth/')) {
      localStorage.removeItem(STORAGE_KEY);
      window.location.href = '/login';
    }
    return Promise.reject(error);
  },
);

/** Extrae el mensaje de error que devuelve la API (o uno generico). */
export function errorMessage(error: unknown): string {
  if (axios.isAxiosError(error)) {
    const data = error.response?.data as { message?: string; errors?: Record<string, string[]> } | undefined;
    if (data?.message) return data.message;
    if (data?.errors) return Object.values(data.errors).flat().join(' ');
    if (!error.response) return 'No se pudo conectar con el servidor';
  }
  return 'Ocurrio un error inesperado';
}

export const authApi = {
  login: (email: string, password: string) => api.post<AuthUser>('/auth/login', { email, password }).then((r) => r.data),
  register: (name: string, email: string, password: string) =>
    api.post<AuthUser>('/auth/register', { name, email, password }).then((r) => r.data),
};

export const categoriesApi = {
  list: () => api.get<Category[]>('/categories').then((r) => r.data),
  create: (name: string, type: CategoryType) => api.post<Category>('/categories', { name, type }).then((r) => r.data),
  remove: (id: number) => api.delete(`/categories/${id}`),
};

export interface TransactionFilters {
  month?: string;
  categoryId?: number;
  type?: CategoryType;
  page?: number;
  pageSize?: number;
}

export const transactionsApi = {
  list: (filters: TransactionFilters) => api.get<Paged<Transaction>>('/transactions', { params: filters }).then((r) => r.data),
  create: (input: TransactionInput) => api.post<Transaction>('/transactions', input).then((r) => r.data),
  update: (id: number, input: TransactionInput) => api.put<Transaction>(`/transactions/${id}`, input).then((r) => r.data),
  remove: (id: number) => api.delete(`/transactions/${id}`),
};

export const summaryApi = {
  get: (month: string) => api.get<Summary>('/summary', { params: { month } }).then((r) => r.data),
};
