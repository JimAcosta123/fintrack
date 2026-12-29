import { useState } from 'react';
import type { ExportFormat } from '../api/client';

interface Props {
  /** Debe lanzar un error si la descarga falla (el padre lo muestra). */
  onExport: (format: ExportFormat) => Promise<void>;
  /** Sin resultados no hay nada que exportar. */
  disabled?: boolean;
}

/** Botones "Exportar CSV" y "Exportar Excel"; muestra cual se esta generando. */
export function ExportButtons({ onExport, disabled = false }: Props) {
  const [busy, setBusy] = useState<ExportFormat | null>(null);

  async function handle(format: ExportFormat) {
    setBusy(format);
    try {
      await onExport(format);
    } catch {
      // el componente padre muestra el mensaje
    } finally {
      setBusy(null);
    }
  }

  const title = disabled ? 'No hay movimientos con estos filtros' : 'Exporta todos los resultados de los filtros actuales';

  return (
    <div className="export-buttons" role="group" aria-label="Exportar movimientos">
      <button type="button" className="btn btn-ghost btn-sm" disabled={disabled || busy !== null} title={title} onClick={() => handle('csv')}>
        {busy === 'csv' ? 'Generando...' : 'Exportar CSV'}
      </button>
      <button type="button" className="btn btn-ghost btn-sm" disabled={disabled || busy !== null} title={title} onClick={() => handle('xlsx')}>
        {busy === 'xlsx' ? 'Generando...' : 'Exportar Excel'}
      </button>
    </div>
  );
}
