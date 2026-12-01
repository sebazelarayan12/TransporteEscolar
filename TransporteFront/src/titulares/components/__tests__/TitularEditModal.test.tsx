import { beforeAll, describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { TitularEditModal } from '../TitularEditModal';
import type { TitularResponse } from '../../types/titular.types';

// useLockBodyScroll (Modal) llama a window.scrollTo, que jsdom no implementa.
beforeAll(() => {
  window.scrollTo = vi.fn();
});

const titular: TitularResponse = {
  id: 1,
  apellido: 'PEREZ',
  nombreContacto: 'Ana',
  direccion: 'Calle 1',
  montoMensualPactado: 100000,
  fechaAlta: '2026-03-01T00:00:00Z',
  fechaBaja: null,
  activo: true,
};

const CASILLA = /Aplicar solo a cuotas pendientes/;

const renderModal = (onSave = vi.fn().mockResolvedValue(undefined)) => {
  render(<TitularEditModal titular={titular} isOpen onClose={vi.fn()} onSave={onSave} isSaving={false} />);
  return { onSave, monto: screen.getByLabelText(/Monto Mensual Pactado/) as HTMLInputElement };
};

const cambiarMonto = async (user: ReturnType<typeof userEvent.setup>, monto: HTMLInputElement, valor: string) => {
  await user.clear(monto);
  await user.type(monto, valor);
};

describe('TitularEditModal - casilla de cuotas pendientes', () => {
  it('no muestra la casilla si el monto no cambió', () => {
    renderModal();

    expect(screen.queryByLabelText(CASILLA)).not.toBeInTheDocument();
  });

  it('al cambiar el monto muestra la casilla marcada por defecto', async () => {
    const user = userEvent.setup();
    const { monto } = renderModal();

    await cambiarMonto(user, monto, '120000');

    expect(screen.getByLabelText(CASILLA)).toBeChecked();
  });

  it('envía aplicarSoloPendientes en true por defecto', async () => {
    const user = userEvent.setup();
    const { monto, onSave } = renderModal();

    await cambiarMonto(user, monto, '120000');
    await user.click(screen.getByRole('button', { name: /Guardar Cambios/ }));

    expect(onSave).toHaveBeenCalledWith(
      expect.objectContaining({ montoMensualPactado: 120000, aplicarSoloPendientes: true }),
      expect.anything(),
    );
  });

  it('si se destilda la casilla envía aplicarSoloPendientes en false', async () => {
    const user = userEvent.setup();
    const { monto, onSave } = renderModal();

    await cambiarMonto(user, monto, '120000');
    await user.click(screen.getByLabelText(CASILLA));
    await user.click(screen.getByRole('button', { name: /Guardar Cambios/ }));

    expect(onSave).toHaveBeenCalledWith(
      expect.objectContaining({ montoMensualPactado: 120000, aplicarSoloPendientes: false }),
      expect.anything(),
    );
  });
});
