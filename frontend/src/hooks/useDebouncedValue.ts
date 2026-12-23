import { useEffect, useState } from 'react';

/** Devuelve `value` solo cuando deja de cambiar durante `delayMs` (evita una peticion por cada tecla). */
export function useDebouncedValue<T>(value: T, delayMs = 350): T {
  const [debounced, setDebounced] = useState(value);
  useEffect(() => {
    const id = setTimeout(() => setDebounced(value), delayMs);
    return () => clearTimeout(id);
  }, [value, delayMs]);
  return debounced;
}
