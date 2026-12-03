namespace CreditoAmbar.Models;

// Datos del crédito al que pertenece una garantía o un aval,
// para mostrarlos sin exponer la entidad Cliente completa.
public class CreditoReferencia
{
    public int Id { get; set; }

    public string Cliente { get; set; } = string.Empty;

    public decimal MontoSolicitado { get; set; }

    public string Estado { get; set; } = string.Empty;
}

public class GarantiaResumen
{
    public int Id { get; set; }

    public CreditoReferencia Credito { get; set; } = new();

    public string Tipo { get; set; } = string.Empty;

    public string Descripcion { get; set; } = string.Empty;

    public decimal ValorEstimado { get; set; }

    public string Estado { get; set; } = string.Empty;

    public string Fotografias { get; set; } = string.Empty;
}

public class AvalResumen
{
    public int Id { get; set; }

    public CreditoReferencia Credito { get; set; } = new();

    public string Nombre { get; set; } = string.Empty;

    public string Telefono { get; set; } = string.Empty;

    public string Direccion { get; set; } = string.Empty;

    public string Relacion { get; set; } = string.Empty;
}
