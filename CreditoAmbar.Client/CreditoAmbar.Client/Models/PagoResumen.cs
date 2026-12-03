namespace CreditoAmbar.Models;

// Cuota tal como la expone la API: con los datos mínimos de su crédito
// y del cliente (sin la entidad Cliente completa).
public class PagoResumen
{
    public int Id { get; set; }

    public int CreditoId { get; set; }

    public int ClienteId { get; set; }

    public string ClienteNombre { get; set; } = string.Empty;

    public int NumeroSemana { get; set; }

    public int TotalSemanas { get; set; }

    public decimal Monto { get; set; }

    public bool Pagado { get; set; }

    public DateTime FechaLimite { get; set; }

    public DateTime? FechaPago { get; set; }

    public bool Vencida => !Pagado && FechaLimite < DateTime.UtcNow;
}

// Resultado de registrar un pago.
public class PagoAplicado
{
    public int PagoId { get; set; }

    public int CreditoId { get; set; }

    public decimal Monto { get; set; }

    public decimal SaldoPendiente { get; set; }

    public bool CreditoLiquidado { get; set; }
}
