namespace CreditoAmbar.Models;

public class Credito
{
    public int Id { get; set; }

    public int ClienteId { get; set; }

    public Cliente? Cliente { get; set; }

    public decimal MontoSolicitado { get; set; }

    public decimal Interes { get; set; }

    public int Semanas { get; set; }

    public decimal PagoSemanal { get; set; }

    public decimal TotalPagar { get; set; }

    public decimal SaldoPendiente { get; set; }

    public bool TieneMora { get; set; }

    public decimal Multa { get; set; }

    public bool Renovable { get; set; }

    public string Estado { get; set; } = "Pendiente";

    public string Motivo { get; set; } = string.Empty;

    public DateTime FechaInicio { get; set; } = DateTime.UtcNow;
}