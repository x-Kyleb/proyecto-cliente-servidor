namespace CreditoAmbar.Models;

// Datos de un cliente que la API puede exponer (sin contraseña),
// más un resumen de sus créditos para el listado del administrador.
public class ClienteResumen
{
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public string Telefono { get; set; } = string.Empty;

    public string Direccion { get; set; } = string.Empty;

    public string INE { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public double Latitud { get; set; }

    public double Longitud { get; set; }

    public int CreditosAprobados { get; set; }

    public int CreditosPendientes { get; set; }

    public decimal SaldoPendiente { get; set; }
}
