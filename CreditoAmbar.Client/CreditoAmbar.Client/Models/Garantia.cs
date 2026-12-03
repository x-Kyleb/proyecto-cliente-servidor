namespace CreditoAmbar.Models;

public class Garantia
{
    public int Id { get; set; }

    public int CreditoId { get; set; }

    public Credito? Credito { get; set; }

    public string Tipo { get; set; } = string.Empty;

    public string Descripcion { get; set; } = string.Empty;

    public decimal ValorEstimado { get; set; }

    public string Estado { get; set; } = string.Empty;

    // URLs de las fotografías del bien, una por línea.
    public string Fotografias { get; set; } = string.Empty;
}
