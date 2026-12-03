using CreditoAmbar.Data;
using CreditoAmbar.Models;
using System.Security.Claims;
using CreditoAmbar.Services;
using Microsoft.EntityFrameworkCore;

namespace CreditoAmbar.Endpoints;

public static class CreditoEndpoints
{
    public static void MapCreditoEndpoints(
        this WebApplication app)
    {
        // Requiere sesión. El administrador puede todo; un cliente solo
        // consulta y solicita sus propios créditos.
        var grupo = app.MapGroup("/api/creditos")
            .RequireAuthorization();

        // Consulta. Con ?clienteId= devuelve solo los créditos de ese cliente.
        // Para un cliente, el filtro se toma siempre de su token.
        grupo.MapGet("/",
            async (int? clienteId, ClaimsPrincipal usuario, AppDbContext db) =>
            {
                if (!usuario.EsAdmin())
                    clienteId = usuario.ClienteId();

                var consulta = db.Creditos.AsNoTracking();

                if (clienteId is not null)
                    consulta = consulta.Where(c => c.ClienteId == clienteId);

                return await Proyectar(db, consulta)
                    .OrderByDescending(c => c.Id)
                    .ToListAsync();
            });

        // Lista breve de créditos para selectores (sin datos del cliente
        // más allá de su nombre). Excluye los rechazados.
        grupo.MapGet("/opciones",
            async (AppDbContext db) =>
            {
                return await db.Creditos
                    .AsNoTracking()
                    .Where(c => c.Estado != ReglasCredito.EstadoRechazado)
                    .OrderByDescending(c => c.Id)
                    .Select(c => new CreditoReferencia
                    {
                        Id = c.Id,
                        Cliente = c.Cliente!.Nombre,
                        MontoSolicitado = c.MontoSolicitado,
                        Estado = c.Estado
                    })
                    .ToListAsync();
            })
            .RequireAuthorization(Roles.PoliticaAdmin);

        grupo.MapGet("/{id:int}",
            async (int id, ClaimsPrincipal usuario, AppDbContext db) =>
            {
                var credito = await Proyectar(db, db.Creditos.AsNoTracking().Where(c => c.Id == id))
                    .FirstOrDefaultAsync();

                // A un cliente no se le revela si existen créditos ajenos.
                return credito is null || !usuario.PuedeVerCliente(credito.ClienteId)
                    ? Results.NotFound(new { mensaje = "El crédito no existe." })
                    : Results.Ok(credito);
            });

        // Alta (solicitud). Queda Pendiente; las cuotas se generan al aprobarla.
        grupo.MapPost("/",
            async (Credito datos,
                   ClaimsPrincipal usuario,
                   AppDbContext db) =>
            {
                // Un cliente solo puede solicitar créditos a su nombre.
                if (!usuario.EsAdmin())
                    datos.ClienteId = usuario.ClienteId();

                var errores = ReglasCredito.Validar(datos.MontoSolicitado, datos.Semanas);

                if (!await db.Clientes.AnyAsync(c => c.Id == datos.ClienteId))
                    errores.Add("Selecciona un cliente existente.");

                if (errores.Count > 0)
                    return Results.BadRequest(new { mensaje = string.Join(" ", errores) });

                var credito = new Credito
                {
                    ClienteId = datos.ClienteId,
                    Motivo = datos.Motivo?.Trim() ?? string.Empty,
                    FechaInicio = DateTime.UtcNow,
                    Renovable = false,
                    Estado = ReglasCredito.EstadoPendiente
                };

                AplicarCondiciones(credito, datos.MontoSolicitado, datos.Semanas);

                db.Creditos.Add(credito);
                await db.SaveChangesAsync();

                return Results.Ok(new { id = credito.Id });
            });

        // Modificación. Solo mientras está Pendiente: un crédito ya aprobado o
        // rechazado no cambia sus condiciones (y aún no tiene cuotas).
        grupo.MapPut("/{id:int}",
            async (int id,
                   Credito datos,
                   AppDbContext db) =>
            {
                var credito = await db.Creditos.FindAsync(id);

                if (credito is null)
                    return Results.NotFound(new { mensaje = "El crédito no existe." });

                if (credito.Estado != ReglasCredito.EstadoPendiente)
                    return Results.Conflict(new { mensaje = $"Solo se pueden modificar créditos pendientes; este está {credito.Estado.ToLower()}." });

                var errores = ReglasCredito.Validar(datos.MontoSolicitado, datos.Semanas);

                if (errores.Count > 0)
                    return Results.BadRequest(new { mensaje = string.Join(" ", errores) });

                AplicarCondiciones(credito, datos.MontoSolicitado, datos.Semanas);
                credito.Motivo = datos.Motivo?.Trim() ?? string.Empty;

                await db.SaveChangesAsync();

                return Results.Ok(new { id = credito.Id });
            })
            .RequireAuthorization(Roles.PoliticaAdmin);

        // Baja. No se permite si ya hay pagos registrados (se perdería el
        // historial de cobranza). Elimina también cuotas, garantías y avales.
        grupo.MapDelete("/{id:int}",
            async (int id, AppDbContext db) =>
            {
                var credito = await db.Creditos.FindAsync(id);

                if (credito is null)
                    return Results.NotFound(new { mensaje = "El crédito no existe." });

                if (await db.Pagos.AnyAsync(p => p.CreditoId == id && p.Pagado))
                    return Results.Conflict(new { mensaje = "No se puede eliminar un crédito que ya tiene pagos registrados." });

                db.Pagos.RemoveRange(db.Pagos.Where(p => p.CreditoId == id));
                db.Garantias.RemoveRange(db.Garantias.Where(g => g.CreditoId == id));
                db.Avales.RemoveRange(db.Avales.Where(a => a.CreditoId == id));
                db.Creditos.Remove(credito);

                await db.SaveChangesAsync();

                return Results.NoContent();
            })
            .RequireAuthorization(Roles.PoliticaAdmin);

        // Al aprobar se genera el calendario de cuotas a partir de ese día.
        grupo.MapPut("/{id:int}/aprobar",
            (int id, AppDbContext db, PagoService pagoService) =>
                CambiarEstado(db, id, ReglasCredito.EstadoAprobado, pagoService))
            .RequireAuthorization(Roles.PoliticaAdmin);

        grupo.MapPut("/{id:int}/rechazar",
            (int id, AppDbContext db) =>
                CambiarEstado(db, id, ReglasCredito.EstadoRechazado, null))
            .RequireAuthorization(Roles.PoliticaAdmin);
    }

    private static IQueryable<CreditoResumen> Proyectar(AppDbContext db, IQueryable<Credito> consulta) =>
        consulta.Select(c => new CreditoResumen
        {
            Id = c.Id,
            ClienteId = c.ClienteId,
            ClienteNombre = c.Cliente!.Nombre,
            MontoSolicitado = c.MontoSolicitado,
            Interes = c.Interes,
            Semanas = c.Semanas,
            PagoSemanal = c.PagoSemanal,
            TotalPagar = c.TotalPagar,
            SaldoPendiente = c.SaldoPendiente,
            Estado = c.Estado,
            Motivo = c.Motivo,
            FechaInicio = c.FechaInicio,
            Cuotas = db.Pagos.Count(p => p.CreditoId == c.Id),
            PagosRealizados = db.Pagos.Count(p => p.CreditoId == c.Id && p.Pagado),
            Garantias = db.Garantias.Count(g => g.CreditoId == c.Id),
            Avales = db.Avales.Count(a => a.CreditoId == c.Id)
        });

    private static void AplicarCondiciones(Credito credito, decimal monto, int semanas)
    {
        credito.MontoSolicitado = monto;
        credito.Semanas = semanas;
        credito.Interes = ReglasCredito.TasaInteres;
        credito.TotalPagar = ReglasCredito.TotalAPagar(monto);
        credito.PagoSemanal = ReglasCredito.PagoSemanal(monto, semanas);
        credito.SaldoPendiente = credito.TotalPagar;
    }

    private static List<Pago> GenerarCalendario(PagoService pagoService, Credito credito)
    {
        var pagos = pagoService.GenerarPagos(credito);

        foreach (var pago in pagos)
            pago.CreditoId = credito.Id;

        return pagos;
    }

    // Solo una solicitud pendiente puede aprobarse o rechazarse.
    private static async Task<IResult> CambiarEstado(AppDbContext db, int id, string nuevoEstado, PagoService? pagoService)
    {
        var credito = await db.Creditos.FindAsync(id);

        if (credito is null)
            return Results.NotFound(new { mensaje = "El crédito no existe." });

        if (credito.Estado != ReglasCredito.EstadoPendiente)
            return Results.Conflict(new { mensaje = $"El crédito ya está {credito.Estado.ToLower()}." });

        credito.Estado = nuevoEstado;

        if (pagoService is not null)
        {
            credito.SaldoPendiente = credito.TotalPagar;
            db.Pagos.AddRange(GenerarCalendario(pagoService, credito));
        }
        else
        {
            // Un crédito rechazado no genera deuda.
            credito.SaldoPendiente = 0;
        }

        await db.SaveChangesAsync();

        return Results.Ok();
    }
}
