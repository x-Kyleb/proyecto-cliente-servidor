using System.Text.Json.Serialization;

namespace CreditoAmbar.Models;

public class Cliente
{
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public string Telefono { get; set; } = string.Empty;

    public string Direccion { get; set; } = string.Empty;

    public string INE { get; set; } = string.Empty;

    public string Fotografia { get; set; } = string.Empty;

    public double Latitud { get; set; }

    public double Longitud { get; set; }

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    [JsonIgnore]
    public ICollection<Credito>? Creditos { get; set; }
}