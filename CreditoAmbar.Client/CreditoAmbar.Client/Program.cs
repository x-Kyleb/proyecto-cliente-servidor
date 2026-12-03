using Blazored.LocalStorage;
using CreditoAmbar.Client.Components;
using CreditoAmbar.Client.Endpoints;
using CreditoAmbar.Client.Repositories;
using CreditoAmbar.Client.Repositories.Interfaces;
using CreditoAmbar.Data;
using CreditoAmbar.Endpoints;
using CreditoAmbar.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.ReferenceHandler =
        ReferenceHandler.IgnoreCycles;
});

var useInMemoryDb =
    builder.Configuration.GetValue<bool>("UseInMemoryDb");

builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (useInMemoryDb)
        options.UseInMemoryDatabase("CreditoAmbarDev");
    else
        options.UseNpgsql(
            builder.Configuration.GetConnectionString("PostgreConnection"));
});

// Sesión del usuario: se valida la firma del token en el servidor.
builder.Services.AddBlazoredLocalStorage();

builder.Services.AddScoped<SesionService>();

// Las páginas llaman a la API del mismo servidor; la dirección base se toma
// de la URL con la que se abrió la aplicación (http o https, cualquier puerto).
// TokenHandler agrega el token JWT de la sesión a cada petición.
builder.Services.AddScoped(sp =>
    new HttpClient(new TokenHandler(
        sp.GetRequiredService<SesionService>(),
        sp.GetRequiredService<NavigationManager>()))
    {
        BaseAddress = new Uri(
            sp.GetRequiredService<NavigationManager>().BaseUri)
    });

builder.Services.AddAuthentication(
    JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            Jwt.Parametros(builder.Configuration);
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(Roles.PoliticaAdmin,
        politica => politica.RequireRole(Roles.Admin));
});

builder.Services.AddScoped<PagoService>();

builder.Services.AddScoped<IClienteRepository,
    ClienteRepository>();

builder.Services
    .AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    // Datos de demostración: solo se cargan si la base no tiene usuarios
    // (base en memoria o base PostgreSQL recién creada). Una base con datos
    // no se modifica.
    DevSeed.Seed(db);

    // Las contraseñas que aún estén en texto plano se guardan como hash.
    // Si la base no está disponible, el inicio de sesión las convierte
    // igualmente la próxima vez que cada usuario entre.
    try
    {
        await Contrasenas.MigrarAsync(db);
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "No se pudieron convertir las contraseñas a hash al iniciar.");
    }
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseAntiforgery();

app.UseAuthentication();

app.UseAuthorization();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapAuthEndpoints();

app.MapDashboardEndpoints();

app.MapClienteEndpoints();

app.MapCreditoEndpoints();

app.MapPagoEndpoints();

app.MapExpedienteEndpoints();

app.Run();
