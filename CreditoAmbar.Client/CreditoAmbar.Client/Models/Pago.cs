namespace CreditoAmbar.Models;

public class Pago
{
    public int Id { get; set; }

    public int CreditoId { get; set; }

    public Credito? Credito { get; set; }

    public int NumeroSemana { get; set; }

    public decimal Monto { get; set; }

    public decimal Multa { get; set; }

    public bool Pagado { get; set; }

    public bool Vencido { get; set; }

    public DateTime FechaLimite { get; set; }

    public DateTime? FechaPago { get; set; }
}