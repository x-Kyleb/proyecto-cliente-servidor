using System.Security.Cryptography;
using System.Text;
using CreditoAmbar.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CreditoAmbar.Services;

// Hash de contraseñas con el PasswordHasher de ASP.NET Core Identity
// (PBKDF2 con sal aleatoria). En la base nunca se guarda el texto plano.
public static class Contrasenas
{
    private static readonly PasswordHasher<object> Hasher = new();
    private static readonly object Usuario = new();

    public static string Hash(string plano) =>
        Hasher.HashPassword(Usuario, plano);

    // Valida una contraseña contra lo guardado. "Rehash" indica que conviene
    // volver a guardarla: lo guardado era texto plano (datos anteriores a
    // este cambio) o un formato de hash antiguo.
    public static (bool Valida, bool Rehash) Verificar(string guardada, string plano)
    {
        if (string.IsNullOrEmpty(guardada) || string.IsNullOrEmpty(plano))
            return (false, false);

        if (EsHash(guardada))
        {
            var resultado = Hasher.VerifyHashedPassword(Usuario, guardada, plano);
            return (resultado != PasswordVerificationResult.Failed,
                    resultado == PasswordVerificationResult.SuccessRehashNeeded);
        }

        var coincide = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(guardada), Encoding.UTF8.GetBytes(plano));

        return (coincide, coincide);
    }

    // Formato de Identity: base64 que empieza con 0x00 (v2, 49 bytes)
    // o 0x01 (v3, 61 bytes o más).
    public static bool EsHash(string valor)
    {
        var bytes = new byte[valor.Length];

        if (!Convert.TryFromBase64String(valor, bytes, out var n))
            return false;

        return (bytes[0] == 0x00 && n == 49) || (bytes[0] == 0x01 && n >= 61);
    }

    // Convierte a hash las contraseñas que aún estén en texto plano
    // (por ejemplo, registros creados antes de este cambio).
    public static async Task MigrarAsync(AppDbContext db)
    {
        var cambios = 0;

        foreach (var u in await db.Usuarios.ToListAsync())
            if (!EsHash(u.Password)) { u.Password = Hash(u.Password); cambios++; }

        foreach (var c in await db.Clientes.ToListAsync())
            if (!EsHash(c.Password)) { c.Password = Hash(c.Password); cambios++; }

        if (cambios > 0)
            await db.SaveChangesAsync();
    }
}
