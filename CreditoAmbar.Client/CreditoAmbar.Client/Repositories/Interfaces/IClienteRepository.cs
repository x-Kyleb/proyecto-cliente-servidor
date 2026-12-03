using CreditoAmbar.Models;

namespace CreditoAmbar.Client.Repositories.Interfaces;

public interface IClienteRepository
{
    Task<List<ClienteResumen>> ObtenerResumen();

    Task<ClienteResumen?> ObtenerResumenPorId(int id);

    Task<Cliente?> ObtenerPorId(int id);

    Task Crear(Cliente cliente);

    Task Actualizar(Cliente cliente);

    Task Eliminar(Cliente cliente);

    Task<bool> UsernameEnUso(string username, int? excluirClienteId = null);

    Task<bool> TieneCreditos(int clienteId);
}
