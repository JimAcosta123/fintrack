import { AxiosError, AxiosHeaders } from 'axios';
import { api, errorMessage, exportApi, filenameFromDisposition, saveBlob } from './client';

describe('filenameFromDisposition', () => {
  it('lee filename simple, con comillas y filename* codificado', () => {
    expect(filenameFromDisposition('attachment; filename=fintrack-movimientos-2026-12.csv', 'x')).toBe('fintrack-movimientos-2026-12.csv');
    expect(filenameFromDisposition('attachment; filename="a b.xlsx"', 'x')).toBe('a b.xlsx');
    expect(filenameFromDisposition("attachment; filename=a.csv; filename*=UTF-8''movimientos%20d%C3%ADa.csv", 'x')).toBe('movimientos día.csv');
  });

  it('usa el nombre por defecto si no hay cabecera', () => {
    expect(filenameFromDisposition(undefined, 'fintrack-movimientos.csv')).toBe('fintrack-movimientos.csv');
  });
});

describe('exportApi.download', () => {
  afterEach(() => vi.restoreAllMocks());

  it('envia los filtros y el formato, sin paginacion, y pide un blob', async () => {
    const blob = new Blob(['x']);
    const get = vi.spyOn(api, 'get').mockResolvedValue({
      data: blob,
      headers: { 'content-disposition': 'attachment; filename=fintrack-movimientos-2026-12-gastos.xlsx' },
    });

    const result = await exportApi.download('xlsx', { month: '2026-12', type: 'Expense' });

    expect(get).toHaveBeenCalledWith('/transactions/export', expect.objectContaining({
      params: { month: '2026-12', type: 'Expense', format: 'xlsx' },
      responseType: 'blob',
    }));
    expect(result).toEqual({ blob, filename: 'fintrack-movimientos-2026-12-gastos.xlsx' });
  });

  it('convierte el error JSON que llega como Blob para mostrar el mensaje de la API', async () => {
    const body = new Blob([JSON.stringify({ status: 400, message: 'El formato debe ser csv o xlsx' })], { type: 'application/json' });
    const error = new AxiosError('fallo', 'ERR_BAD_REQUEST', undefined, undefined, {
      data: body, status: 400, statusText: '', headers: {}, config: { headers: new AxiosHeaders() },
    });
    vi.spyOn(api, 'get').mockRejectedValue(error);

    const failure = await exportApi.download('csv', {}).catch((e: unknown) => e);

    expect(errorMessage(failure)).toBe('El formato debe ser csv o xlsx');
  });
});

describe('saveBlob', () => {
  it('descarga el archivo con el nombre indicado y libera la URL', () => {
    vi.useFakeTimers();
    const create = vi.fn(() => 'blob:fake');
    const revoke = vi.fn();
    Object.assign(URL, { createObjectURL: create, revokeObjectURL: revoke });
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {});

    saveBlob(new Blob(['a']), 'movimientos.csv');

    expect(click).toHaveBeenCalledTimes(1);
    const link = click.mock.contexts[0] as HTMLAnchorElement;
    expect(link.download).toBe('movimientos.csv');
    expect(document.querySelector('a[download]')).toBeNull(); // el enlace temporal se quita
    vi.runAllTimers();
    expect(revoke).toHaveBeenCalledWith('blob:fake');
    vi.useRealTimers();
  });
});
