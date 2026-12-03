namespace CreditoAmbar.Models;

// Reglas del negocio para los créditos. Las usan tanto la API (que es la que
// decide) como las pantallas (para mostrar una vista previa del cálculo).
public static class ReglasCredito
{
    public const string EstadoPendiente = "Pendiente";

    public const string EstadoAprobado = "Aprobado";

    public const string EstadoRechazado = "Rechazado";

    // Aprobado y con todas sus cuotas pagadas.
    public const string EstadoLiquidado = "Liquidado";

    public const decimal TasaInteres = 20;

    public const decimal MontoMinimo = 500;

    public const decimal MontoMaximo = 100_000;

    public const int SemanasMinimo = 1;

    public const int SemanasMaximo = 52;

    public static decimal TotalAPagar(decimal monto) =>
        Math.Round(monto + monto * TasaInteres / 100, 2);

    public static decimal PagoSemanal(decimal monto, int semanas) =>
        semanas > 0 ? Math.Round(TotalAPagar(monto) / semanas, 2) : 0;

    public static List<string> Validar(decimal monto, int semanas)
    {
        var errores = new List<string>();

        if (monto < MontoMinimo || monto > MontoMaximo)
            errores.Add($"El monto debe estar entre ${MontoMinimo:N0} y ${MontoMaximo:N0}.");

        if (semanas < SemanasMinimo || semanas > SemanasMaximo)
            errores.Add($"El plazo debe ser de {SemanasMinimo} a {SemanasMaximo} semanas.");

        return errores;
    }
}

// Crédito tal como lo expone la API: con el nombre del cliente,
// sin la entidad Cliente completa (que incluye su contraseña).
public class CreditoResumen
{
    public int Id { get; set; }

    public int ClienteId { get; set; }

    public string ClienteNombre { get; set; } = string.Empty;

    public decimal MontoSolicitado { get; set; }

    public decimal Interes { get; set; }

    public int Semanas { get; set; }

    public decimal PagoSemanal { get; set; }

    public decimal TotalPagar { get; set; }

    public decimal SaldoPendiente { get; set; }

    public string Estado { get; set; } = string.Empty;

    public string Motivo { get; set; } = string.Empty;

    public DateTime FechaInicio { get; set; }

    public int Cuotas { get; set; }

    public int PagosRealizados { get; set; }

    public int Garantias { get; set; }

    public int Avales { get; set; }
}
