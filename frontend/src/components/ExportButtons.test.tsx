import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ExportButtons } from './ExportButtons';

describe('ExportButtons', () => {
  it('llama a onExport con el formato y muestra que se esta generando', async () => {
    const user = userEvent.setup();
    let finish: () => void = () => {};
    const onExport = vi.fn(() => new Promise<void>((resolve) => { finish = resolve; }));
    render(<ExportButtons onExport={onExport} />);

    await user.click(screen.getByRole('button', { name: 'Exportar Excel' }));

    expect(onExport).toHaveBeenCalledWith('xlsx');
    expect(screen.getByRole('button', { name: 'Generando...' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Exportar CSV' })).toBeDisabled(); // no se lanzan dos a la vez
    finish();
    expect(await screen.findByRole('button', { name: 'Exportar Excel' })).toBeEnabled();
  });

  it('se deshabilita cuando no hay resultados', () => {
    render(<ExportButtons onExport={vi.fn()} disabled />);

    expect(screen.getByRole('button', { name: 'Exportar CSV' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Exportar Excel' })).toBeDisabled();
  });

  it('si la descarga falla vuelve a habilitar los botones', async () => {
    const user = userEvent.setup();
    render(<ExportButtons onExport={vi.fn().mockRejectedValue(new Error('fallo'))} />);

    await user.click(screen.getByRole('button', { name: 'Exportar CSV' }));

    expect(await screen.findByRole('button', { name: 'Exportar CSV' })).toBeEnabled();
  });
});
