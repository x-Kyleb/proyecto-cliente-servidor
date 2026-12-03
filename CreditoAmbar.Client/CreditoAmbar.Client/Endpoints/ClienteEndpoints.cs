using System.Text.RegularExpressions;
using CreditoAmbar.Client.Repositories.Interfaces;
using CreditoAmbar.Models;
using CreditoAmbar.Services;

namespace CreditoAmbar.Endpoints;

public static class ClienteEndpoints
{
    public static void MapClienteEndpoints(
        this WebApplication app)
    {
        // Administración de clientes: solo el administrador.
        var grupo = app.MapGroup("/api/clientes")
            .RequireAuthorization(Roles.PoliticaAdmin);

        // Registro público desde el portal: crea únicamente la cuenta de
        // cliente; no requiere sesión.
        app.MapPost("/api/registro",
            (Cliente cliente, IClienteRepository repo) => Registrar(cliente, repo))
            .AllowAnonymous();

        // Consulta: listado con resumen de créditos (sin contraseñas).
        grupo.MapGet("/",
            async (IClienteRepository repo) =>
            {
                return Results.Ok(await repo.ObtenerResumen());
            });

        // Consulta de un cliente.
        grupo.MapGet("/{id:int}",
            async (int id,
                   IClienteRepository repo) =>
            {
                var cliente = await repo.ObtenerResumenPorId(id);

                return cliente is null
                    ? Results.NotFound(new { mensaje = "El cliente no existe." })
                    : Results.Ok(cliente);
            });

        // Alta.
        grupo.MapPost("/",
            (Cliente cliente, IClienteRepository repo) => Registrar(cliente, repo));

        // Modificación. Si la contraseña viene vacía se conserva la actual.
        grupo.MapPut("/{id:int}",
            async (int id,
                   Cliente datos,
                   IClienteRepository repo) =>
            {
                var cliente = await repo.ObtenerPorId(id);

                if (cliente is null)
                    return Results.NotFound(new { mensaje = "El cliente no existe." });

                Normalizar(datos);

                var errores = Validar(datos, esNuevo: false);

                if (errores.Count > 0)
                    return Results.BadRequest(new { mensaje = string.Join(" ", errores) });

                if (await repo.UsernameEnUso(datos.Username, excluirClienteId: id))
                    return Results.Conflict(new { mensaje = $"El usuario \"{datos.Username}\" ya está registrado." });

                cliente.Nombre = datos.Nombre;
                cliente.Telefono = datos.Telefono;
                cliente.Direccion = datos.Direccion;
                cliente.INE = datos.INE;
                cliente.Username = datos.Username;
                cliente.Latitud = datos.Latitud;
                cliente.Longitud = datos.Longitud;

                if (!string.IsNullOrWhiteSpace(datos.Password))
                    cliente.Password = Contrasenas.Hash(datos.Password);

                await repo.Actualizar(cliente);

                return Results.Ok(await repo.ObtenerResumenPorId(id));
            });

        // Baja. No se permite si el cliente tiene créditos, para no perder
        // el historial financiero (la relación borra en cascada).
        grupo.MapDelete("/{id:int}",
            async (int id,
                   IClienteRepository repo) =>
            {
                var cliente = await repo.ObtenerPorId(id);

                if (cliente is null)
                    return Results.NotFound(new { mensaje = "El cliente no existe." });

                if (await repo.TieneCreditos(id))
                    return Results.Conflict(new { mensaje = $"No se puede eliminar a {cliente.Nombre} porque tiene créditos registrados." });

                await repo.Eliminar(cliente);

                return Results.NoContent();
            });
    }

    private static async Task<IResult> Registrar(Cliente cliente, IClienteRepository repo)
    {
        Normalizar(cliente);

        var errores = Validar(cliente, esNuevo: true);

        if (errores.Count > 0)
            return Results.BadRequest(new { mensaje = string.Join(" ", errores) });

        if (await repo.UsernameEnUso(cliente.Username))
            return Results.Conflict(new { mensaje = $"El usuario \"{cliente.Username}\" ya está registrado." });

        cliente.Id = 0;
        cliente.Password = Contrasenas.Hash(cliente.Password);

        await repo.Crear(cliente);

        return Results.Created(
            $"/api/clientes/{cliente.Id}",
            await repo.ObtenerResumenPorId(cliente.Id));
    }

    private static void Normalizar(Cliente c)
    {
        c.Nombre = c.Nombre?.Trim() ?? string.Empty;
        c.Telefono = c.Telefono?.Trim() ?? string.Empty;
        c.Direccion = c.Direccion?.Trim() ?? string.Empty;
        c.INE = c.INE?.Trim().ToUpper() ?? string.Empty;
        c.Username = c.Username?.Trim() ?? string.Empty;
        c.Fotografia ??= string.Empty;
        c.Password ??= string.Empty;
    }

    private static List<string> Validar(Cliente c, bool esNuevo)
    {
        var errores = new List<string>();

        if (c.Nombre.Length < 3)
            errores.Add("El nombre debe tener al menos 3 caracteres.");

        if (!Regex.IsMatch(c.Telefono, @"^\d{10}$"))
            errores.Add("El teléfono debe tener 10 dígitos.");

        if (string.IsNullOrWhiteSpace(c.Direccion))
            errores.Add("La dirección es obligatoria.");

        if (!Regex.IsMatch(c.Username, @"^\S{4,}$"))
            errores.Add("El usuario debe tener al menos 4 caracteres y sin espacios.");

        if (esNuevo && c.Password.Length < 6)
            errores.Add("La contraseña debe tener al menos 6 caracteres.");

        if (!esNuevo && c.Password.Length is > 0 and < 6)
            errores.Add("La nueva contraseña debe tener al menos 6 caracteres.");

        return errores;
    }
}
