using CreditoAmbar.Client.Repositories.Interfaces;
using CreditoAmbar.Data;
using CreditoAmbar.Models;
using Microsoft.EntityFrameworkCore;

namespace CreditoAmbar.Client.Repositories;

public class ClienteRepository : IClienteRepository
{
    private readonly AppDbContext _context;

    public ClienteRepository(AppDbContext context)
    {
        _context = context;
    }

    private IQueryable<ClienteResumen> ConsultaResumen() =>
        _context.Clientes
            .AsNoTracking()
            .Select(c => new ClienteResumen
            {
                Id = c.Id,
                Nombre = c.Nombre,
                Telefono = c.Telefono,
                Direccion = c.Direccion,
                INE = c.INE,
                Username = c.Username,
                Latitud = c.Latitud,
                Longitud = c.Longitud,
                CreditosAprobados = _context.Creditos
                    .Count(x => x.ClienteId == c.Id && x.Estado == "Aprobado"),
                CreditosPendientes = _context.Creditos
                    .Count(x => x.ClienteId == c.Id && x.Estado == "Pendiente"),
                SaldoPendiente = _context.Creditos
                    .Where(x => x.ClienteId == c.Id && x.Estado == "Aprobado")
                    .Sum(x => x.SaldoPendiente)
            });

    public async Task<List<ClienteResumen>> ObtenerResumen()
    {
        return await ConsultaResumen()
            .OrderBy(c => c.Nombre)
            .ToListAsync();
    }

    public async Task<ClienteResumen?> ObtenerResumenPorId(int id)
    {
        return await ConsultaResumen()
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<Cliente?> ObtenerPorId(int id)
    {
        return await _context.Clientes.FindAsync(id);
    }

    public async Task Crear(Cliente cliente)
    {
        _context.Clientes.Add(cliente);

        await _context.SaveChangesAsync();
    }

    public async Task Actualizar(Cliente cliente)
    {
        _context.Clientes.Update(cliente);

        await _context.SaveChangesAsync();
    }

    public async Task Eliminar(Cliente cliente)
    {
        _context.Clientes.Remove(cliente);

        await _context.SaveChangesAsync();
    }

    // El usuario debe ser único entre clientes y personal, porque ambos
    // inician sesión en la misma pantalla.
    public async Task<bool> UsernameEnUso(string username, int? excluirClienteId = null)
    {
        var normalizado = username.Trim().ToLower();

        var enClientes = await _context.Clientes.AnyAsync(c =>
            c.Username.ToLower() == normalizado &&
            (excluirClienteId == null || c.Id != excluirClienteId));

        if (enClientes)
            return true;

        return await _context.Usuarios.AnyAsync(u =>
            u.Username.ToLower() == normalizado);
    }

    public async Task<bool> TieneCreditos(int clienteId)
    {
        return await _context.Creditos.AnyAsync(c => c.ClienteId == clienteId);
    }
}
