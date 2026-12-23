import { AxiosError, AxiosHeaders } from 'axios';
import { STORAGE_KEY, errorMessage, isTokenExpired, readStoredUser } from './client';

/** Crea un JWT sin firma valida, solo con el payload (el cliente no verifica firmas). */
function fakeToken(payload: object): string {
  const b64 = (o: object) => btoa(JSON.stringify(o)).replace(/=+$/, '').replace(/\+/g, '-').replace(/\//g, '_');
  return `${b64({ alg: 'HS256' })}.${b64(payload)}.firma`;
}

const nowSec = () => Math.floor(Date.now() / 1000);

describe('isTokenExpired', () => {
  it('detecta tokens vencidos y vigentes', () => {
    expect(isTokenExpired(fakeToken({ exp: nowSec() - 10 }))).toBe(true);
    expect(isTokenExpired(fakeToken({ exp: nowSec() + 3600 }))).toBe(false);
  });

  it('trata un token malformado como vencido', () => {
    expect(isTokenExpired('no-es-un-jwt')).toBe(true);
  });
});

describe('readStoredUser', () => {
  beforeEach(() => localStorage.clear());

  it('devuelve la sesion guardada si el token sigue vigente', () => {
    const user = { token: fakeToken({ exp: nowSec() + 3600 }), name: 'Ana', email: 'ana@test.com' };
    localStorage.setItem(STORAGE_KEY, JSON.stringify(user));
    expect(readStoredUser()).toEqual(user);
  });

  it('descarta y borra una sesion vencida o corrupta', () => {
    localStorage.setItem(STORAGE_KEY, JSON.stringify({ token: fakeToken({ exp: nowSec() - 1 }), name: 'A', email: 'a@a.com' }));
    expect(readStoredUser()).toBeNull();
    expect(localStorage.getItem(STORAGE_KEY)).toBeNull();

    localStorage.setItem(STORAGE_KEY, '{no es json');
    expect(readStoredUser()).toBeNull();
  });
});

describe('errorMessage', () => {
  const withResponse = (data: unknown, status = 400) =>
    new AxiosError('fallo', 'ERR_BAD_REQUEST', undefined, undefined, {
      data, status, statusText: '', headers: {}, config: { headers: new AxiosHeaders() },
    });

  it('usa el mensaje uniforme de la API', () => {
    expect(errorMessage(withResponse({ status: 409, message: 'Ya existe una cuenta con ese email' }, 409))).toBe('Ya existe una cuenta con ese email');
  });

  it('une los errores de validacion si no hay mensaje', () => {
    expect(errorMessage(withResponse({ errors: { amount: ['Monto invalido'], date: ['Fecha requerida'] } }))).toBe('Monto invalido Fecha requerida');
  });

  it('distingue la falta de conexion de un error desconocido', () => {
    expect(errorMessage(new AxiosError('Network Error', 'ERR_NETWORK'))).toBe('No se pudo conectar con el servidor');
    expect(errorMessage(new Error('x'))).toBe('Ocurrio un error inesperado');
  });
});
