using FluentAssertions;
using Moq;
using TransporteEscolar.Application.Interfaces;
using TransporteEscolar.Application.PagosMensuales.Queries;
using TransporteEscolar.Domain.Entities;

namespace TransporteEscolar.Tests.Application.Queries;

public class GetTitularesConPagosQueryHandlerTests
{
    // 2026-12-01 02:00 UTC = 30/11 23:00 en Argentina: el mes corriente es noviembre 2026.
    private static readonly DateTimeOffset Ahora = new(2026, 12, 1, 2, 0, 0, TimeSpan.Zero);

    private readonly Mock<IPagoMensualRepository> _pagos = new();

    private sealed class RelojFijo : TimeProvider
    {
        private readonly DateTimeOffset _ahora;

        public RelojFijo(DateTimeOffset ahora) => _ahora = ahora;

        public override DateTimeOffset GetUtcNow() => _ahora;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private GetTitularesConPagosQueryHandler CrearHandler() =>
        new(_pagos.Object, new RelojFijo(Ahora));

    private static Titular CrearTitular(int id, string apellido = "Perez", decimal montoPactado = 120000m)
    {
        var titular = new Titular(apellido, "Ana", "Calle 1", montoPactado);
        typeof(Titular).GetProperty(nameof(Titular.Id))!.SetValue(titular, id);
        return titular;
    }

    private void ConfigurarTitulares(params Titular[] titulares) =>
        _pagos
            .Setup(r => r.GetTitularesConPagosAsync(It.IsAny<string?>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((titulares.ToList(), titulares.Length));

    [Fact]
    public async Task Handle_DevuelveCuotaMesActual_ConElMontoGeneradoDelMesCorriente()
    {
        ConfigurarTitulares(CrearTitular(1));
        _pagos
            .Setup(r => r.GetMontosCuotaPorTitularAsync(It.IsAny<IReadOnlyCollection<int>>(), 11, 2026, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, decimal> { [1] = 135000m });

        var resultado = await CrearHandler().Handle(new GetTitularesConPagosQuery(null, 1, 20), CancellationToken.None);

        resultado.Data.Should().ContainSingle();
        resultado.Data[0].CuotaMesActual.Should().Be(135000m);
    }

    [Fact]
    public async Task Handle_CuotaMesActualNull_SiElTitularNoTieneCuotaEseMes()
    {
        ConfigurarTitulares(CrearTitular(1));
        _pagos
            .Setup(r => r.GetMontosCuotaPorTitularAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, decimal>());

        var resultado = await CrearHandler().Handle(new GetTitularesConPagosQuery(null, 1, 20), CancellationToken.None);

        resultado.Data[0].CuotaMesActual.Should().BeNull();
    }

    [Fact]
    public async Task Handle_UsaLaFechaDeArgentina_AlPedirLasCuotasDelMes()
    {
        ConfigurarTitulares(CrearTitular(1));
        _pagos
            .Setup(r => r.GetMontosCuotaPorTitularAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, decimal>());

        await CrearHandler().Handle(new GetTitularesConPagosQuery(null, 1, 20), CancellationToken.None);

        // En UTC ya es diciembre, pero en Argentina todavía es 30/11.
        _pagos.Verify(
            r => r.GetMontosCuotaPorTitularAsync(It.IsAny<IReadOnlyCollection<int>>(), 11, 2026, It.IsAny<CancellationToken>()),
            Times.Once);
        _pagos.Verify(
            r => r.GetMontosCuotaPorTitularAsync(It.IsAny<IReadOnlyCollection<int>>(), 12, It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_ConservaLosDemasCampos_yElTotalCount()
    {
        var titular = CrearTitular(7, apellido: "Gomez", montoPactado: 98000m);
        ConfigurarTitulares(titular);
        _pagos
            .Setup(r => r.GetMontosCuotaPorTitularAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, decimal> { [7] = 105000m });

        var resultado = await CrearHandler().Handle(new GetTitularesConPagosQuery(null, 1, 20), CancellationToken.None);

        resultado.TotalCount.Should().Be(1);
        var respuesta = resultado.Data[0];
        respuesta.Id.Should().Be(7);
        respuesta.Apellido.Should().Be(titular.Apellido);
        respuesta.MontoMensualPactado.Should().Be(98000m);
        respuesta.CuotaMesActual.Should().Be(105000m);
    }
}
