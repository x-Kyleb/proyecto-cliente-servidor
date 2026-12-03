using CreditoAmbar.Client.Models;
using CreditoAmbar.Models;
using Microsoft.EntityFrameworkCore;

namespace CreditoAmbar.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Cliente> Clientes => Set<Cliente>();

    public DbSet<Credito> Creditos => Set<Credito>();

    public DbSet<Pago> Pagos => Set<Pago>();

    public DbSet<Aval> Avales => Set<Aval>();

    public DbSet<Garantia> Garantias => Set<Garantia>();

    public DbSet<Usuario> Usuarios => Set<Usuario>();
}