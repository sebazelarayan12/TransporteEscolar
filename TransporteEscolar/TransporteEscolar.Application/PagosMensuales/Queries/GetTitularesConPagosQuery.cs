using MediatR;
using TransporteEscolar.Application.DTOs;
using TransporteEscolar.Application.Interfaces;
using TransporteEscolar.Application.Mappers;

namespace TransporteEscolar.Application.PagosMensuales.Queries;

public sealed record GetTitularesConPagosQuery(
    string? Search,
    int PageNumber,
    int PageSize) : IRequest<PaginationModel.ResponsePagination<TitularModel.Response>>;

public sealed class GetTitularesConPagosQueryHandler : IRequestHandler<GetTitularesConPagosQuery, PaginationModel.ResponsePagination<TitularModel.Response>>
{
    private const string ZonaArgentina = "America/Buenos_Aires";

    private readonly IPagoMensualRepository _repository;
    private readonly TimeProvider _timeProvider;

    public GetTitularesConPagosQueryHandler(IPagoMensualRepository repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<PaginationModel.ResponsePagination<TitularModel.Response>> Handle(
        GetTitularesConPagosQuery request,
        CancellationToken cancellationToken)
    {
        var (titulares, totalCount) = await _repository.GetTitularesConPagosAsync(
            request.Search,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        var zona = TimeZoneInfo.FindSystemTimeZoneById(ZonaArgentina);
        var hoyArgentina = TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), zona).DateTime;

        var montosCuota = await _repository.GetMontosCuotaPorTitularAsync(
            titulares.Select(t => t.Id).ToList(),
            hoyArgentina.Month,
            hoyArgentina.Year,
            cancellationToken);

        var data = titulares
            .Select(t => TitularMapper.MapearAResponse(t) with
            {
                CuotaMesActual = montosCuota.TryGetValue(t.Id, out var monto) ? monto : null
            })
            .ToList();

        return data.ToResponsePagination(totalCount);
    }
}
