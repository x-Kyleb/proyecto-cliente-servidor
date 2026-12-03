using CreditoAmbar.Data;
using CreditoAmbar.Services;
using Microsoft.EntityFrameworkCore;

namespace CreditoAmbar.Client.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        // Inicio de sesión (público). Busca al usuario por nombre y compara
        // la contraseña contra el hash guardado.
        app.MapPost("/api/login",
            async (
                LoginRequest request,
                AppDbContext context,
                IConfiguration config) =>
            {
                var username = request.Username?.Trim() ?? string.Empty;
                var password = request.Password ?? string.Empty;

                var usuario = await context.Usuarios
                    .FirstOrDefaultAsync(x => x.Username == username);

                if (usuario is not null)
                {
                    var (valida, rehash) = Contrasenas.Verificar(usuario.Password, password);

                    if (valida)
                    {
                        if (rehash)
                        {
                            usuario.Password = Contrasenas.Hash(password);
                            await context.SaveChangesAsync();
                        }

                        return Respuesta(config, usuario.Username, usuario.Rol, 0);
                    }
                }

                var cliente = await context.Clientes
                    .FirstOrDefaultAsync(x => x.Username == username);

                if (cliente is not null)
                {
                    var (valida, rehash) = Contrasenas.Verificar(cliente.Password, password);

                    if (valida)
                    {
                        if (rehash)
                        {
                            cliente.Password = Contrasenas.Hash(password);
                            await context.SaveChangesAsync();
                        }

                        return Respuesta(config, cliente.Username, Roles.Cliente, cliente.Id);
                    }
                }

                return Results.Unauthorized();
            })
            .AllowAnonymous();
    }

    private static IResult Respuesta(IConfiguration config, string username, string rol, int clienteId) =>
        Results.Ok(new
        {
            token = Jwt.Generar(config, username, rol, clienteId),
            rol,
            clienteId
        });
}

public class LoginRequest
{
    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
