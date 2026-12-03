using System.Text.RegularExpressions;
using CreditoAmbar.Data;
using CreditoAmbar.Models;
using CreditoAmbar.Services;
using Microsoft.EntityFrameworkCore;

namespace CreditoAmbar.Endpoints;

// Expediente de un crédito: garantías (bienes) y avales (personas).
public static class ExpedienteEndpoints
{
    public static readonly string[] EstadosGarantia = { "En revisión", "Activa", "Liberada" };

    public static void MapExpedienteEndpoints(
        this WebApplication app)
    {
        // El expediente solo lo administra el personal.
        MapGarantias(app.MapGroup("/api/garantias").RequireAuthorization(Roles.PoliticaAdmin));

        MapAvales(app.MapGroup("/api/avales").RequireAuthorization(Roles.PoliticaAdmin));
    }

    // ---------- Garantías ----------

    private static void MapGarantias(RouteGroupBuilder grupo)
    {
        grupo.MapGet("/",
            async (int? creditoId, AppDbContext db) =>
            {
                var consulta = db.Garantias.AsNoTracking();

                if (creditoId is not null)
                    consulta = consulta.Where(g => g.CreditoId == creditoId);

                return Results.Ok(await ProyectarGarantias(consulta)
                    .OrderByDescending(g => g.Id)
                    .ToListAsync());
            });

        grupo.MapGet("/{id:int}",
            async (int id, AppDbContext db) =>
            {
                var garantia = await ProyectarGarantias(db.Garantias.AsNoTracking().Where(g => g.Id == id))
                    .FirstOrDefaultAsync();

                return garantia is null
                    ? Results.NotFound(new { mensaje = "La garantía no existe." })
                    : Results.Ok(garantia);
            });

        grupo.MapPost("/",
            async (Garantia datos, AppDbContext db) =>
            {
                NormalizarGarantia(datos);

                var error = ValidarGarantia(datos) ?? await ValidarCredito(db, datos.CreditoId);

                if (error is not null)
                    return Results.BadRequest(new { mensaje = error });

                var garantia = new Garantia();
                CopiarGarantia(datos, garantia);

                db.Garantias.Add(garantia);
                await db.SaveChangesAsync();

                return Results.Created($"/api/garantias/{garantia.Id}", new { id = garantia.Id });
            });

        grupo.MapPut("/{id:int}",
            async (int id, Garantia datos, AppDbContext db) =>
            {
                var garantia = await db.Garantias.FindAsync(id);

                if (garantia is null)
                    return Results.NotFound(new { mensaje = "La garantía no existe." });

                NormalizarGarantia(datos);

                var error = ValidarGarantia(datos) ??
                    (datos.CreditoId != garantia.CreditoId ? await ValidarCredito(db, datos.CreditoId) : null);

                if (error is not null)
                    return Results.BadRequest(new { mensaje = error });

                CopiarGarantia(datos, garantia);
                await db.SaveChangesAsync();

                return Results.Ok(new { id = garantia.Id });
            });

        grupo.MapDelete("/{id:int}",
            async (int id, AppDbContext db) =>
            {
                var garantia = await db.Garantias.FindAsync(id);

                if (garantia is null)
                    return Results.NotFound(new { mensaje = "La garantía no existe." });

                db.Garantias.Remove(garantia);
                await db.SaveChangesAsync();

                return Results.NoContent();
            });
    }

    private static IQueryable<GarantiaResumen> ProyectarGarantias(IQueryable<Garantia> consulta) =>
        consulta.Select(g => new GarantiaResumen
        {
            Id = g.Id,
            Credito = new CreditoReferencia
            {
                Id = g.CreditoId,
                Cliente = g.Credito!.Cliente!.Nombre,
                MontoSolicitado = g.Credito.MontoSolicitado,
                Estado = g.Credito.Estado
            },
            Tipo = g.Tipo,
            Descripcion = g.Descripcion,
            ValorEstimado = g.ValorEstimado,
            Estado = g.Estado,
            Fotografias = g.Fotografias
        });

    private static void NormalizarGarantia(Garantia g)
    {
        g.Tipo = g.Tipo?.Trim() ?? string.Empty;
        g.Descripcion = g.Descripcion?.Trim() ?? string.Empty;
        g.Estado = g.Estado?.Trim() ?? string.Empty;

        // Una URL por línea; se descartan líneas vacías.
        g.Fotografias = string.Join("\n",
            (g.Fotografias ?? string.Empty)
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    private static string? ValidarGarantia(Garantia g)
    {
        var errores = new List<string>();

        if (string.IsNullOrWhiteSpace(g.Tipo))
            errores.Add("Selecciona el tipo de bien.");

        if (g.Descripcion.Length < 5)
            errores.Add("La descripción debe tener al menos 5 caracteres.");

        if (g.ValorEstimado <= 0)
            errores.Add("El valor estimado debe ser mayor que cero.");

        if (!EstadosGarantia.Contains(g.Estado))
            errores.Add("Selecciona un estado válido.");

        var urlInvalida = g.Fotografias
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Any(u => !Uri.TryCreate(u, UriKind.Absolute, out var uri) ||
                      (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps));

        if (urlInvalida)
            errores.Add("Cada fotografía debe ser una URL que empiece con http:// o https://.");

        return errores.Count > 0 ? string.Join(" ", errores) : null;
    }

    private static void CopiarGarantia(Garantia origen, Garantia destino)
    {
        destino.CreditoId = origen.CreditoId;
        destino.Tipo = origen.Tipo;
        destino.Descripcion = origen.Descripcion;
        destino.ValorEstimado = origen.ValorEstimado;
        destino.Estado = origen.Estado;
        destino.Fotografias = origen.Fotografias;
    }

    // ---------- Avales ----------

    private static void MapAvales(RouteGroupBuilder grupo)
    {
        grupo.MapGet("/",
            async (int? creditoId, AppDbContext db) =>
            {
                var consulta = db.Avales.AsNoTracking();

                if (creditoId is not null)
                    consulta = consulta.Where(a => a.CreditoId == creditoId);

                return Results.Ok(await ProyectarAvales(consulta)
                    .OrderBy(a => a.Nombre)
                    .ToListAsync());
            });

        grupo.MapGet("/{id:int}",
            async (int id, AppDbContext db) =>
            {
                var aval = await ProyectarAvales(db.Avales.AsNoTracking().Where(a => a.Id == id))
                    .FirstOrDefaultAsync();

                return aval is null
                    ? Results.NotFound(new { mensaje = "El aval no existe." })
                    : Results.Ok(aval);
            });

        grupo.MapPost("/",
            async (Aval datos, AppDbContext db) =>
            {
                NormalizarAval(datos);

                var error = ValidarAval(datos) ?? await ValidarCredito(db, datos.CreditoId);

                if (error is not null)
                    return Results.BadRequest(new { mensaje = error });

                var aval = new Aval();
                CopiarAval(datos, aval);

                db.Avales.Add(aval);
                await db.SaveChangesAsync();

                return Results.Created($"/api/avales/{aval.Id}", new { id = aval.Id });
            });

        grupo.MapPut("/{id:int}",
            async (int id, Aval datos, AppDbContext db) =>
            {
                var aval = await db.Avales.FindAsync(id);

                if (aval is null)
                    return Results.NotFound(new { mensaje = "El aval no existe." });

                NormalizarAval(datos);

                var error = ValidarAval(datos) ??
                    (datos.CreditoId != aval.CreditoId ? await ValidarCredito(db, datos.CreditoId) : null);

                if (error is not null)
                    return Results.BadRequest(new { mensaje = error });

                CopiarAval(datos, aval);
                await db.SaveChangesAsync();

                return Results.Ok(new { id = aval.Id });
            });

        grupo.MapDelete("/{id:int}",
            async (int id, AppDbContext db) =>
            {
                var aval = await db.Avales.FindAsync(id);

                if (aval is null)
                    return Results.NotFound(new { mensaje = "El aval no existe." });

                db.Avales.Remove(aval);
                await db.SaveChangesAsync();

                return Results.NoContent();
            });
    }

    private static IQueryable<AvalResumen> ProyectarAvales(IQueryable<Aval> consulta) =>
        consulta.Select(a => new AvalResumen
        {
            Id = a.Id,
            Credito = new CreditoReferencia
            {
                Id = a.CreditoId,
                Cliente = a.Credito!.Cliente!.Nombre,
                MontoSolicitado = a.Credito.MontoSolicitado,
                Estado = a.Credito.Estado
            },
            Nombre = a.Nombre,
            Telefono = a.Telefono,
            Direccion = a.Direccion,
            Relacion = a.Relacion
        });

    private static void NormalizarAval(Aval a)
    {
        a.Nombre = a.Nombre?.Trim() ?? string.Empty;
        a.Telefono = a.Telefono?.Trim() ?? string.Empty;
        a.Direccion = a.Direccion?.Trim() ?? string.Empty;
        a.Relacion = a.Relacion?.Trim() ?? string.Empty;
    }

    private static string? ValidarAval(Aval a)
    {
        var errores = new List<string>();

        if (a.Nombre.Length < 3)
            errores.Add("El nombre debe tener al menos 3 caracteres.");

        if (!Regex.IsMatch(a.Telefono, @"^\d{10}$"))
            errores.Add("El teléfono debe tener 10 dígitos.");

        if (string.IsNullOrWhiteSpace(a.Direccion))
            errores.Add("La dirección es obligatoria.");

        if (string.IsNullOrWhiteSpace(a.Relacion))
            errores.Add("Indica la relación con el cliente.");

        return errores.Count > 0 ? string.Join(" ", errores) : null;
    }

    private static void CopiarAval(Aval origen, Aval destino)
    {
        destino.CreditoId = origen.CreditoId;
        destino.Nombre = origen.Nombre;
        destino.Telefono = origen.Telefono;
        destino.Direccion = origen.Direccion;
        destino.Relacion = origen.Relacion;
    }

    // ---------- Común ----------

    // El crédito debe existir y no estar rechazado.
    private static async Task<string?> ValidarCredito(AppDbContext db, int creditoId)
    {
        var credito = await db.Creditos.AsNoTracking()
            .Where(c => c.Id == creditoId)
            .Select(c => new { c.Estado })
            .FirstOrDefaultAsync();

        if (credito is null)
            return "Selecciona un crédito existente.";

        if (credito.Estado == "Rechazado")
            return "No se pueden agregar garantías ni avales a un crédito rechazado.";

        return null;
    }
}
