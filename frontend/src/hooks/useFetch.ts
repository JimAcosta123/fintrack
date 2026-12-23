import axios from 'axios';
import { useEffect, useRef, useState } from 'react';
import { errorMessage } from '../api/client';

interface FetchState<T> {
  key: string | null;
  data: T | null;
  error: string;
}

export interface FetchResult<T> {
  /** Ultimo dato recibido (se conserva mientras carga el siguiente, para no parpadear). */
  data: T | null;
  error: string;
  /** true mientras la respuesta mostrada no corresponde a la `key` actual. */
  loading: boolean;
}

/**
 * Carga datos cada vez que cambia `key` (una cadena que resume los parametros de la consulta).
 * - Cancela la peticion anterior si `key` cambia antes de que responda (sin condiciones de carrera).
 * - `loading` se deriva comparando claves, en vez de asignarse dentro del efecto.
 */
export function useFetch<T>(key: string, fetcher: (signal: AbortSignal) => Promise<T>): FetchResult<T> {
  const [state, setState] = useState<FetchState<T>>({ key: null, data: null, error: '' });

  // Siempre se usa el fetcher mas reciente sin que sea dependencia del efecto
  const fetcherRef = useRef(fetcher);
  useEffect(() => {
    fetcherRef.current = fetcher;
  });

  useEffect(() => {
    const controller = new AbortController();
    fetcherRef.current(controller.signal).then(
      (data) => setState({ key, data, error: '' }),
      (err: unknown) => {
        if (!axios.isCancel(err)) setState((prev) => ({ key, data: prev.data, error: errorMessage(err) }));
      },
    );
    return () => controller.abort();
  }, [key]);

  return { data: state.data, error: state.error, loading: state.key !== key };
}
