import { describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { PrivacyModeProvider } from '../../../shared/hooks/usePrivacyMode';
import { DiciembreRow } from '../DiciembreRow';
import type { DiciembreTitularItem } from '../../types/diciembre.types';

const titular: DiciembreTitularItem = {
  titularId: 1,
  apellido: 'PEREZ',
  nombreContacto: 'Ana',
  pasajeros: ['Juan'],
  estado: 'Va',
  montoPactado: 120000,
  montoDiciembre: 120000,
  pagoMensualId: 10,
  totalPagado: 0,
  cuotaPreexistente: false,
};

const renderRow = (onGuardar = vi.fn()) => {
  render(
    <PrivacyModeProvider>
      <DiciembreRow titular={titular} isSaving={false} onGuardar={onGuardar} />
    </PrivacyModeProvider>,
  );
  return { input: screen.getByLabelText('Monto de diciembre') as HTMLInputElement, onGuardar };
};

describe('DiciembreRow - campo de monto', () => {
  it('al borrar todo el monto el campo queda vacío (no vuelve al monto pactado)', async () => {
    const user = userEvent.setup();
    const { input } = renderRow();

    await user.clear(input);

    expect(input.value).toBe('');
  });

  it('borrando dígito por dígito con Backspace el campo queda vacío', async () => {
    const user = userEvent.setup();
    const { input } = renderRow();

    await user.click(input);
    await user.keyboard('{End}');
    await user.keyboard('{Backspace>9/}');

    expect(input.value).toBe('');
  });

  it('borrando con Backspace y escribiendo, queda solo lo escrito', async () => {
    const user = userEvent.setup();
    const { input } = renderRow();

    await user.click(input);
    await user.keyboard('{End}');
    await user.keyboard('{Backspace>9/}');
    await user.keyboard('45000');

    expect(input.value).toBe('45.000');
  });

  it('se puede borrar y escribir un monto nuevo y se guarda ese monto', async () => {
    const user = userEvent.setup();
    const { input, onGuardar } = renderRow();

    await user.clear(input);
    await user.type(input, '45000');

    expect(input.value).toBe('45.000');

    await user.click(screen.getByRole('button', { name: 'Guardar' }));

    expect(onGuardar).toHaveBeenCalledWith(
      expect.objectContaining({ decision: 'va', monto: 45000 }),
      expect.anything(),
    );
  });

  it('con el campo vacío no deja guardar y muestra el error', async () => {
    const user = userEvent.setup();
    const { input } = renderRow();

    await user.clear(input);

    expect(screen.getByRole('button', { name: 'Guardar' })).toBeDisabled();
    expect(await screen.findByText('Ingresá un monto válido')).toBeInTheDocument();
  });
});
