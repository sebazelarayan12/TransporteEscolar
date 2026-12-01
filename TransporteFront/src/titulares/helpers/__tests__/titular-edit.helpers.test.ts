import { describe, expect, it } from 'vitest';
import { planificarEdicionTitular } from '../titular-edit.helpers';
import type { TitularResponse } from '../../types/titular.types';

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

const sinCambios = {
  apellido: 'PEREZ',
  nombreContacto: 'Ana',
  direccion: 'Calle 1',
  montoMensualPactado: 100000,
};

describe('planificarEdicionTitular', () => {
  it('sin cambios no actualiza datos ni ajusta monto', () => {
    const plan = planificarEdicionTitular(titular, sinCambios);

    expect(plan.cambiaDatos).toBe(false);
    expect(plan.nuevoMonto).toBeNull();
  });

  it('si solo cambia el monto lo manda al ajuste y no actualiza datos', () => {
    const plan = planificarEdicionTitular(titular, { ...sinCambios, montoMensualPactado: 120000 });

    expect(plan.cambiaDatos).toBe(false);
    expect(plan.nuevoMonto).toBe(120000);
  });

  it('si cambian datos y monto, los datos conservan el monto original', () => {
    const plan = planificarEdicionTitular(titular, {
      ...sinCambios,
      direccion: 'Calle 2',
      montoMensualPactado: 120000,
    });

    expect(plan.cambiaDatos).toBe(true);
    expect(plan.datos).toEqual({ ...sinCambios, direccion: 'Calle 2', montoMensualPactado: 100000 });
    expect(plan.nuevoMonto).toBe(120000);
  });

  it('si solo cambian datos no ajusta monto', () => {
    const plan = planificarEdicionTitular(titular, { ...sinCambios, apellido: 'GOMEZ' });

    expect(plan.cambiaDatos).toBe(true);
    expect(plan.nuevoMonto).toBeNull();
  });
});
