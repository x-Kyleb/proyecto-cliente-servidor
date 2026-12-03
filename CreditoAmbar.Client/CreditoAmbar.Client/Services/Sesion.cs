using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components;
using Microsoft.IdentityModel.Tokens;

namespace CreditoAmbar.Services;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Cliente = "Cliente";

    // Nombre de la política de autorización que exige rol de administrador.
    public const string PoliticaAdmin = "SoloAdmin";

    public const string ClaimClienteId = "clienteId";
}

// Emisión y validación del token JWT con la misma configuración en todo el sistema.
public static class Jwt
{
    public static TokenValidationParameters Parametros(IConfiguration config) => new()
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = config["Jwt:Issuer"],
        ValidAudience = config["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!)),
        ClockSkew = TimeSpan.FromMinutes(1)
    };

    public static string Generar(IConfiguration config, string username, string rol, int clienteId)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, username),
            new(ClaimTypes.Role, rol)
        };

        if (clienteId > 0)
            claims.Add(new Claim(Roles.ClaimClienteId, clienteId.ToString()));

        var credenciales = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: credenciales);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

// Datos del usuario autenticado tomados del token (nunca de valores editables del navegador).
public static class Permisos
{
    public static bool EsAdmin(this ClaimsPrincipal usuario) =>
        usuario.IsInRole(Roles.Admin);

    public static int ClienteId(this ClaimsPrincipal usuario) =>
        int.TryParse(usuario.FindFirst(Roles.ClaimClienteId)?.Value, out var id) ? id : 0;

    // El administrador puede ver todo; un cliente solo sus propios datos.
    public static bool PuedeVerCliente(this ClaimsPrincipal usuario, int clienteId) =>
        usuario.EsAdmin() || (clienteId > 0 && usuario.ClienteId() == clienteId);
}

public record SesionUsuario(string Username, string Rol, int ClienteId)
{
    public bool EsAdmin => Rol == Roles.Admin;
    public bool EsCliente => Rol == Roles.Cliente && ClienteId > 0;
}

// Sesión del navegador actual. El rol y el id del cliente se obtienen
// validando la firma del token en el servidor, así que editar el
// almacenamiento local del navegador no cambia los permisos.
public class SesionService
{
    private readonly ILocalStorageService _storage;
    private readonly TokenValidationParameters _parametros;

    private string? _token;
    private SesionUsuario? _sesion;

    public SesionService(ILocalStorageService storage, IConfiguration config)
    {
        _storage = storage;
        _parametros = Jwt.Parametros(config);
    }

    public string? Token => _sesion is null ? null : _token;

    public async Task<SesionUsuario?> ObtenerAsync()
    {
        string? token;

        try
        {
            token = await _storage.GetItemAsync<string>("token");
        }
        catch (InvalidOperationException)
        {
            // Prerenderizado: todavía no hay acceso al navegador.
            return null;
        }

        if (token == _token && _sesion is not null)
            return _sesion;

        _token = token;
        _sesion = Validar(token);

        return _sesion;
    }

    public async Task IniciarAsync(string token)
    {
        await _storage.SetItemAsync("token", token);
        _token = token;
        _sesion = Validar(token);
    }

    public async Task CerrarAsync()
    {
        _token = null;
        _sesion = null;

        try
        {
            await _storage.RemoveItemAsync("token");
            // Claves que guardaban versiones anteriores del sistema.
            await _storage.RemoveItemAsync("rol");
            await _storage.RemoveItemAsync("clienteId");
        }
        catch (InvalidOperationException)
        {
        }
    }

    private SesionUsuario? Validar(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        try
        {
            var principal = new JwtSecurityTokenHandler()
                .ValidateToken(token, _parametros, out _);

            var rol = principal.FindFirst(ClaimTypes.Role)?.Value;

            if (rol is not (Roles.Admin or Roles.Cliente))
                return null;

            return new SesionUsuario(
                principal.Identity?.Name ?? string.Empty,
                rol,
                principal.ClienteId());
        }
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
        {
            // Token alterado, vencido o con formato inválido.
            return null;
        }
    }
}

// Agrega el token a cada llamada que las páginas hacen a la API. Si la API
// responde 401 (token vencido o inválido), cierra la sesión y manda al login.
public class TokenHandler : DelegatingHandler
{
    private readonly SesionService _sesion;
    private readonly NavigationManager _nav;

    public TokenHandler(SesionService sesion, NavigationManager nav)
        : base(new HttpClientHandler())
    {
        _sesion = sesion;
        _nav = nav;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        await _sesion.ObtenerAsync();

        var token = _sesion.Token;

        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var respuesta = await base.SendAsync(request, cancellationToken);

        var esLogin = request.RequestUri?.AbsolutePath.EndsWith("/api/login", StringComparison.OrdinalIgnoreCase) == true;

        if (respuesta.StatusCode == HttpStatusCode.Unauthorized && token is not null && !esLogin)
        {
            await _sesion.CerrarAsync();
            _nav.NavigateTo("/login", true);
        }

        return respuesta;
    }
}
