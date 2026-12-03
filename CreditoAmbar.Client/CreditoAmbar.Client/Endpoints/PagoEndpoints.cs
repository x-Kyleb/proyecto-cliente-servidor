using CreditoAmbar.Data;
using System.Security.Claims;
using CreditoAmbar.Models;
using CreditoAmbar.Services;
using Microsoft.EntityFrameworkCore;

namespace CreditoAmbar.Endpoints;

public static class PagoEndpoints
{
    public static void MapPagoEndpoints(
        this WebApplication app)
    {
        // Todas las cuotas (administrador).
        app.MapGet("/api/pagos",
            async (AppDbContext db) =>
            {
                return await Proyectar(db.Pagos.AsNoTracking())
                    .OrderBy(p => p.FechaLimite)
                    .ThenBy(p => p.CreditoId)
                    .ToListAsync();
            })
            .RequireAuthorization(Roles.PoliticaAdmin);

        // Cuotas de un cliente (portal del cliente).
        app.MapGet("/api/pagos/cliente/{clienteId:int}",
            async (int clienteId, ClaimsPrincipal usuario, AppDbContext db) =>
            {
                // Un cliente solo puede consultar sus propias cuotas.
                if (!usuario.PuedeVerCliente(clienteId))
                    return Results.Forbid();

                return Results.Ok(await Proyectar(db.Pagos.AsNoTracking()
                        .Where(p => p.Credito!.ClienteId == clienteId))
                    .OrderBy(p => p.CreditoId)
                    .ThenBy(p => p.NumeroSemana)
                    .ToListAsync());
            })
            .RequireAuthorization();

        // Registra el pago de una cuota: la marca como pagada, guarda la fecha
        // y descuenta el monto del saldo del crédito. Si el saldo llega a cero,
        // el crédito queda Liquidado.
        app.MapPut("/api/pagos/pagar/{id:int}",
            async (int id, ClaimsPrincipal usuario, AppDbContext db) =>
            {
                var pago = await db.Pagos
                    .Include(p => p.Credito)
                    .FirstOrDefaultAsync(p => p.Id == id);

                // Un cliente solo puede pagar cuotas de sus propios créditos;
                // las ajenas se reportan como inexistentes.
                if (pago is null || !usuario.PuedeVerCliente(pago.Credito!.ClienteId))
                    return Results.NotFound(new { mensaje = "La cuota no existe." });

                if (pago.Pagado)
                    return Results.Conflict(new { mensaje = $"La cuota de la semana {pago.NumeroSemana} ya estaba pagada." });

                var credito = pago.Credito!;

                if (credito.Estado != ReglasCredito.EstadoAprobado)
                    return Results.Conflict(new { mensaje = $"Solo se pueden pagar cuotas de créditos aprobados; este está {credito.Estado.ToLower()}." });

                // Las cuotas se pagan en orden: primero la semana más antigua.
                var anteriorPendiente = await db.Pagos
                    .Where(p => p.CreditoId == credito.Id && !p.Pagado && p.NumeroSemana < pago.NumeroSemana)
                    .OrderBy(p => p.NumeroSemana)
                    .Select(p => (int?)p.NumeroSemana)
                    .FirstOrDefaultAsync();

                if (anteriorPendiente is not null)
                    return Results.Conflict(new { mensaje = $"Primero debe pagarse la cuota de la semana {anteriorPendiente}." });

                pago.Pagado = true;
                pago.Vencido = false;
                pago.FechaPago = DateTime.UtcNow;

                credito.SaldoPendiente = Math.Max(0, credito.SaldoPendiente - pago.Monto);

                // Se liquida cuando ya no queda ninguna cuota por pagar.
                var quedanCuotas = await db.Pagos.AnyAsync(p =>
                    p.CreditoId == credito.Id && p.Id != pago.Id && !p.Pagado);

                if (!quedanCuotas)
                {
                    credito.SaldoPendiente = 0;
                    credito.Estado = ReglasCredito.EstadoLiquidado;
                }

                await db.SaveChangesAsync();

                return Results.Ok(new PagoAplicado
                {
                    PagoId = pago.Id,
                    CreditoId = credito.Id,
                    Monto = pago.Monto,
                    SaldoPendiente = credito.SaldoPendiente,
                    CreditoLiquidado = credito.Estado == ReglasCredito.EstadoLiquidado
                });
            })
            .RequireAuthorization();
    }

    private static IQueryable<PagoResumen> Proyectar(IQueryable<Pago> consulta) =>
        consulta.Select(p => new PagoResumen
        {
            Id = p.Id,
            CreditoId = p.CreditoId,
            ClienteId = p.Credito!.ClienteId,
            ClienteNombre = p.Credito.Cliente!.Nombre,
            NumeroSemana = p.NumeroSemana,
            TotalSemanas = p.Credito.Semanas,
            Monto = p.Monto,
            Pagado = p.Pagado,
            FechaLimite = p.FechaLimite,
            FechaPago = p.FechaPago
        });
}
