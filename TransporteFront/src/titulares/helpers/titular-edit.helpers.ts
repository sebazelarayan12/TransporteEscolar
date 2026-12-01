import type { TitularResponse, TitularUpdateRequest } from '../types/titular.types';

export interface PlanEdicionTitular {
  /** Datos a guardar con el update del titular, siempre con el monto pactado original. */
  datos: TitularUpdateRequest;
  /** true si cambió apellido, contacto o dirección. */
  cambiaDatos: boolean;
  /** Nuevo monto pactado a aplicar con el ajuste de monto (actualiza cuotas pendientes), o null si no cambió. */
  nuevoMonto: number | null;
}

/**
 * Separa la edición del titular en dos operaciones: los datos personales van por el update
 * y el monto pactado va por el ajuste de monto, que también actualiza las cuotas pendientes.
 */
export const planificarEdicionTitular = (
  titular: TitularResponse,
  editado: TitularUpdateRequest,
): PlanEdicionTitular => {
  const cambiaDatos =
    editado.apellido !== titular.apellido ||
    editado.nombreContacto !== titular.nombreContacto ||
    editado.direccion !== titular.direccion;

  return {
    datos: {
      apellido: editado.apellido,
      nombreContacto: editado.nombreContacto,
      direccion: editado.direccion,
      montoMensualPactado: titular.montoMensualPactado,
    },
    cambiaDatos,
    nuevoMonto: editado.montoMensualPactado !== titular.montoMensualPactado ? editado.montoMensualPactado : null,
  };
};
