using System.Globalization;
using CreditoAmbar.Data;
using CreditoAmbar.Models;
using CreditoAmbar.Services;
using Microsoft.EntityFrameworkCore;

namespace CreditoAmbar.Endpoints;

// Indicadores, calendario de cobranza y reportes. Todo se calcula a partir
// de las tablas Creditos y Pagos; no hay cifras fijas.
public static class DashboardEndpoints
{
    private static readonly CultureInfo Es = new("es-MX");

    public static void MapDashboardEndpoints(
        this WebApplication app)
    {
        var grupo = app.MapGroup("/api")
            .RequireAuthorization(Roles.PoliticaAdmin);

        grupo.MapGet("/dashboard",
            async (AppDbContext db) =>
            {
                var (creditos, cuotas) = await Cargar(db);
                var hoy = DateTime.UtcNow;

                // Semana actual de lunes a domingo.
                var inicioSemana = hoy.Date.AddDays(-(((int)hoy.DayOfWeek + 6) % 7));
                var finSemana = inicioSemana.AddDays(7);

                var vencidas = cuotas.Where(c => c.EstaVencida(hoy)).ToList();
                var cuotasSemana = cuotas.Where(c => c.FechaLimite >= inicioSemana && c.FechaLimite < finSemana).ToList();

                return new DashboardData
                {
                    PrestamosActivos = creditos.Count(c => c.Estado == ReglasCredito.EstadoAprobado),
                    SolicitudesPendientes = creditos.Count(c => c.Estado == ReglasCredito.EstadoPendiente),
                    CapitalPrestado = creditos.Where(c => c.Otorgado).Sum(c => c.Monto),
                    SaldoPorCobrar = creditos.Where(c => c.Estado == ReglasCredito.EstadoAprobado).Sum(c => c.Saldo),
                    CobradoSemana = cuotasSemana.Where(c => c.Pagado).Sum(c => c.Monto),
                    MontoSemana = cuotasSemana.Sum(c => c.Monto),
                    CuotasSemana = cuotasSemana.Count,
                    CuotasSemanaPagadas = cuotasSemana.Count(c => c.Pagado),
                    ClientesMorosos = vencidas.Select(c => c.ClienteId).Distinct().Count(),
                    CuotasVencidas = vencidas.Count,
                    MontoVencido = vencidas.Sum(c => c.Monto),
                    PagosRealizados = cuotas.Count(c => c.Pagado),
                    PagosPendientes = cuotas.Count(c => !c.Pagado),
                    Movimientos = Movimientos(creditos, cuotas, hoy, 6)
                };
            });

        // Contador para la campana de la barra superior.
        grupo.MapGet("/dashboard/alertas",
            async (AppDbContext db) =>
            {
                var hoy = DateTime.UtcNow;

                return new AlertasData
                {
                    CuotasVencidas = await db.Pagos.CountAsync(p => !p.Pagado && p.FechaLimite < hoy),
                    SolicitudesPendientes = await db.Creditos.CountAsync(c => c.Estado == ReglasCredito.EstadoPendiente)
                };
            });

        // Cuotas de un mes agrupadas por día de vencimiento.
        grupo.MapGet("/dashboard/calendario",
            async (int? anio, int? mes, AppDbContext db) =>
            {
                var hoy = DateTime.UtcNow;
                var a = anio ?? hoy.Year;
                var m = mes is >= 1 and <= 12 ? mes.Value : hoy.Month;

                var desde = new DateTime(a, m, 1, 0, 0, 0, DateTimeKind.Utc);
                var hasta = desde.AddMonths(1);

                var (_, cuotas) = await Cargar(db, desde, hasta);

                var dias = cuotas
                    .GroupBy(c => c.FechaLimite.Day)
                    .OrderBy(g => g.Key)
                    .Select(g => new DiaCalendario
                    {
                        Dia = g.Key,
                        Estado = g.Any(c => c.EstaVencida(hoy)) ? "late"
                               : g.All(c => c.Pagado) ? "paid"
                               : "pending",
                        Cuotas = g.OrderBy(c => c.Cliente).Select(c => new CuotaDia
                        {
                            Cliente = c.Cliente,
                            CreditoId = c.CreditoId,
                            Semana = c.NumeroSemana,
                            Monto = c.Monto,
                            Pagado = c.Pagado,
                            Vencida = c.EstaVencida(hoy)
                        }).ToList()
                    })
                    .ToList();

                return new CalendarioMes { Anio = a, Mes = m, Dias = dias };
            });

        // Reporte financiero de los últimos meses (por defecto 6).
        grupo.MapGet("/reportes",
            async (int? meses, AppDbContext db) =>
            {
                var (creditos, cuotas) = await Cargar(db);
                var hoy = DateTime.UtcNow;
                var n = Math.Clamp(meses ?? 6, 1, 24);

                var vencidas = cuotas.Where(c => c.EstaVencida(hoy)).ToList();
                var pagadas = cuotas.Where(c => c.Pagado).ToList();
                var otorgados = creditos.Where(c => c.Otorgado).ToList();

                var inicioMesActual = new DateTime(hoy.Year, hoy.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                var listaMeses = new List<ReporteMes>();

                for (var i = n - 1; i >= 0; i--)
                {
                    var desde = inicioMesActual.AddMonths(-i);
                    var hasta = desde.AddMonths(1);

                    var pagadasMes = pagadas.Where(c => c.FechaPago >= desde && c.FechaPago < hasta).ToList();
                    var otorgadosMes = otorgados.Where(c => c.FechaAprobacion >= desde && c.FechaAprobacion < hasta).ToList();

                    // Cuotas exigibles: vencían en el mes y su fecha ya pasó.
                    var exigibles = cuotas.Where(c => c.FechaLimite >= desde && c.FechaLimite < hasta && c.FechaLimite < hoy).ToList();

                    listaMeses.Add(new ReporteMes
                    {
                        Anio = desde.Year,
                        Mes = desde.Month,
                        Nombre = Es.TextInfo.ToTitleCase(desde.ToString("MMMM yyyy", Es)),
                        Cobrado = pagadasMes.Sum(c => c.Monto),
                        Intereses = pagadasMes.Sum(c => c.Interes),
                        CreditosOtorgados = otorgadosMes.Count,
                        MontoOtorgado = otorgadosMes.Sum(c => c.Monto),
                        CuotasExigibles = exigibles.Count,
                        CuotasExigiblesPagadas = exigibles.Count(c => c.Pagado),
                        Cumplimiento = exigibles.Count == 0 ? null
                            : Math.Round(100.0 * exigibles.Count(c => c.Pagado) / exigibles.Count, 1)
                    });
                }

                return new ReporteFinanciero
                {
                    TotalCobrado = pagadas.Sum(c => c.Monto),
                    CuotasPagadas = pagadas.Count,
                    InteresesCobrados = pagadas.Sum(c => c.Interes),
                    CreditosActivos = creditos.Count(c => c.Estado == ReglasCredito.EstadoAprobado),
                    SaldoPorCobrar = creditos.Where(c => c.Estado == ReglasCredito.EstadoAprobado).Sum(c => c.Saldo),
                    ClientesMorosos = vencidas.Select(c => c.ClienteId).Distinct().Count(),
                    CuotasVencidas = vencidas.Count,
                    MontoVencido = vencidas.Sum(c => c.Monto),
                    CreditosOtorgados = otorgados.Count,
                    CapitalOtorgado = otorgados.Sum(c => c.Monto),
                    Meses = listaMeses,
                    Actividad = Movimientos(creditos, cuotas, hoy, 8)
                };
            });
    }

    // ---------- datos ----------

    private record CreditoInfo(int Id, int ClienteId, string Cliente, decimal Monto, decimal Saldo,
                               string Estado, DateTime FechaSolicitud, DateTime? FechaAprobacion)
    {
        public bool Otorgado => Estado is ReglasCredito.EstadoAprobado or ReglasCredito.EstadoLiquidado;
    }

    private record CuotaInfo(int CreditoId, int ClienteId, string Cliente, int NumeroSemana, int Semanas,
                             decimal Monto, decimal TasaInteres, bool Pagado, DateTime FechaLimite, DateTime? FechaPago)
    {
        public bool EstaVencida(DateTime hoy) => !Pagado && FechaLimite < hoy;

        // Parte de la cuota que corresponde a interés: total = capital × (1 + tasa).
        public decimal Interes => Math.Round(Monto * TasaInteres / (100 + TasaInteres), 2);
    }

    private static async Task<(List<CreditoInfo>, List<CuotaInfo>)> Cargar(
        AppDbContext db, DateTime? desde = null, DateTime? hasta = null)
    {
        var consultaCuotas = db.Pagos.AsNoTracking();

        if (desde is not null && hasta is not null)
            consultaCuotas = consultaCuotas.Where(p => p.FechaLimite >= desde && p.FechaLimite < hasta);

        var cuotas = await consultaCuotas
            .Select(p => new CuotaInfo(
                p.CreditoId,
                p.Credito!.ClienteId,
                p.Credito.Cliente!.Nombre,
                p.NumeroSemana,
                p.Credito.Semanas,
                p.Monto,
                p.Credito.Interes,
                p.Pagado,
                p.FechaLimite,
                p.FechaPago))
            .ToListAsync();

        if (desde is not null)
            return (new List<CreditoInfo>(), cuotas);

        // La fecha de aprobación se deduce del calendario: la primera cuota
        // vence una semana después de aprobar el crédito.
        var primeraCuota = await db.Pagos.AsNoTracking()
            .GroupBy(p => p.CreditoId)
            .Select(g => new { CreditoId = g.Key, Primera = g.Min(p => p.FechaLimite) })
            .ToDictionaryAsync(x => x.CreditoId, x => x.Primera);

        var creditos = (await db.Creditos.AsNoTracking()
                .Select(c => new { c.Id, c.ClienteId, Cliente = c.Cliente!.Nombre, c.MontoSolicitado, c.SaldoPendiente, c.Estado, c.FechaInicio })
                .ToListAsync())
            .Select(c => new CreditoInfo(c.Id, c.ClienteId, c.Cliente, c.MontoSolicitado, c.SaldoPendiente, c.Estado, c.FechaInicio,
                primeraCuota.TryGetValue(c.Id, out var f) ? f.AddDays(-7) : null))
            .ToList();

        return (creditos, cuotas);
    }

    // Últimos eventos: pagos recibidos, créditos solicitados/aprobados y cuotas vencidas.
    private static List<Movimiento> Movimientos(List<CreditoInfo> creditos, List<CuotaInfo> cuotas, DateTime hoy, int cantidad)
    {
        var lista = new List<Movimiento>();

        lista.AddRange(cuotas.Where(c => c.Pagado && c.FechaPago is not null).Select(c => new Movimiento
        {
            Fecha = c.FechaPago!.Value,
            Cliente = c.Cliente,
            Descripcion = $"Pago de la cuota {c.NumeroSemana} de {c.Semanas} · crédito #{c.CreditoId}",
            Monto = c.Monto,
            Estado = "Pago recibido",
            Tipo = "success"
        }));

        lista.AddRange(cuotas.Where(c => c.EstaVencida(hoy)).Select(c => new Movimiento
        {
            Fecha = c.FechaLimite,
            Cliente = c.Cliente,
            Descripcion = $"Cuota {c.NumeroSemana} de {c.Semanas} sin pagar · crédito #{c.CreditoId}",
            Monto = c.Monto,
            Estado = "Cuota vencida",
            Tipo = "danger"
        }));

        foreach (var c in creditos)
        {
            lista.Add(new Movimiento
            {
                Fecha = c.FechaSolicitud,
                Cliente = c.Cliente,
                Descripcion = $"Solicitud de crédito #{c.Id}",
                Monto = c.Monto,
                Estado = c.Estado == ReglasCredito.EstadoRechazado ? "Rechazada" : "Solicitud",
                Tipo = c.Estado == ReglasCredito.EstadoRechazado ? "danger" : "warning"
            });

            if (c.FechaAprobacion is not null)
                lista.Add(new Movimiento
                {
                    Fecha = c.FechaAprobacion.Value,
                    Cliente = c.Cliente,
                    Descripcion = $"Crédito #{c.Id} aprobado",
                    Monto = c.Monto,
                    Estado = c.Estado == ReglasCredito.EstadoLiquidado ? "Liquidado" : "Aprobado",
                    Tipo = "info"
                });
        }

        return lista
            .OrderByDescending(m => m.Fecha)
            .Take(cantidad)
            .ToList();
    }
}
