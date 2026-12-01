using TransporteEscolar.Domain.Entities;

namespace TransporteEscolar.Application.Interfaces;

public interface IPagoMensualRepository
{
    Task<PagoMensual?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<List<PagoMensual>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<List<PagoMensual>> GetByTitularIdAsync(int titularId, CancellationToken cancellationToken = default);
    /// <summary>
    /// Borra las cuotas del titular desde el período (anioDesde, mesDesde) en adelante, inclusive.
    /// Los períodos anteriores quedan como historial.
    /// </summary>
    Task DeleteFuturosByTitularIdAsync(int titularId, int anioDesde, int mesDesde, CancellationToken cancellationToken = default);
    Task<List<PagoMensual>> GetVencidosAsync(CancellationToken cancellationToken = default);
    Task<List<PagoMensual>> GetPendientesAsync(CancellationToken cancellationToken = default);
    Task<PagoMensual?> GetByTitularMesAnioAsync(int titularId, int mes, int anio, CancellationToken cancellationToken = default);
    Task<List<PagoMensual>> GetByMesAnioAsync(int mes, int anio, CancellationToken cancellationToken = default);
    Task<(List<PagoMovimiento> Movimientos, int TotalCount)> ObtenerMovimientosAsync(
        DateTimeOffset fechaDesde,
        DateTimeOffset fechaHasta,
        int? titularId,
        string? medioPago,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<PagoMovimiento?> GetMovimientoByIdAsync(int movimientoId, CancellationToken cancellationToken = default);
    /// <summary>
    /// Devuelve los movimientos cargados por el bot para un mismo mensaje de origen (sin tracking, con su pago cargado).
    /// Lista vacía si no existe.
    /// </summary>
    Task<List<PagoMovimiento>> GetMovimientosPorOrigenMensajeIdAsync(string origenMensajeId, CancellationToken cancellationToken = default);
    /// <summary>
    /// Devuelve todos los movimientos de un grupo (un pago del bot), con tracking, para poder eliminarlos.
    /// </summary>
    Task<List<PagoMovimiento>> GetMovimientosPorGrupoIdAsync(Guid grupoId, CancellationToken cancellationToken = default);
    /// <summary>
    /// Persiste en un único SaveChanges los movimientos agregados al contexto.
    /// Devuelve false si hubo una violación de unicidad (otro pedido con el mismo mensaje ya guardó el pago).
    /// </summary>
    Task<bool> GuardarPagoDeBotAsync(CancellationToken cancellationToken = default);
    /// <summary>
    /// Elimina los movimientos indicados en un único SaveChanges.
    /// </summary>
    Task EliminarMovimientosAsync(IReadOnlyCollection<PagoMovimiento> movimientos, CancellationToken cancellationToken = default);
    Task<(List<Titular> Titulares, int TotalCount)> GetTitularesConPagosAsync(string? search, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    /// <summary>
    /// Devuelve el monto generado de la cuota del mes/año indicado por titular.
    /// Los titulares sin cuota en ese período no aparecen en el diccionario.
    /// </summary>
    Task<Dictionary<int, decimal>> GetMontosCuotaPorTitularAsync(IReadOnlyCollection<int> titularIds, int mes, int anio, CancellationToken cancellationToken = default);
    Task<PagoMensual> AddAsync(PagoMensual pagoMensual, CancellationToken cancellationToken = default);
    Task UpdateAsync(PagoMensual pagoMensual, CancellationToken cancellationToken = default);
    Task<bool> ExisteAsync(int id, CancellationToken cancellationToken = default);
}
