namespace CreditoAmbar.Models;

// Indicadores del panel del administrador, calculados con los datos reales.
public class DashboardData
{
    public int PrestamosActivos { get; set; }

    public int SolicitudesPendientes { get; set; }

    public decimal CapitalPrestado { get; set; }

    public decimal SaldoPorCobrar { get; set; }

    // Cuotas que vencen en la semana actual: cuánto suman y cuánto ya se cobró.
    public decimal CobradoSemana { get; set; }

    public decimal MontoSemana { get; set; }

    public int CuotasSemana { get; set; }

    public int CuotasSemanaPagadas { get; set; }

    public int ClientesMorosos { get; set; }

    public int CuotasVencidas { get; set; }

    public decimal MontoVencido { get; set; }

    public int PagosRealizados { get; set; }

    public int PagosPendientes { get; set; }

    public List<Movimiento> Movimientos { get; set; } = new();
}

// Evento reciente: pago recibido, crédito solicitado o cuota vencida.
public class Movimiento
{
    public DateTime Fecha { get; set; }

    public string Cliente { get; set; } = string.Empty;

    public string Descripcion { get; set; } = string.Empty;

    public decimal Monto { get; set; }

    // Texto de la etiqueta y su tipo visual: success, warning, danger o info.
    public string Estado { get; set; } = string.Empty;

    public string Tipo { get; set; } = string.Empty;
}

public class AlertasData
{
    public int CuotasVencidas { get; set; }

    public int SolicitudesPendientes { get; set; }

    public int Total => CuotasVencidas + SolicitudesPendientes;
}

// Calendario de cobranza de un mes.
public class CalendarioMes
{
    public int Anio { get; set; }

    public int Mes { get; set; }

    public List<DiaCalendario> Dias { get; set; } = new();
}

public class DiaCalendario
{
    public int Dia { get; set; }

    // "paid", "pending" o "late" (clases del calendario).
    public string Estado { get; set; } = string.Empty;

    public List<CuotaDia> Cuotas { get; set; } = new();
}

public class CuotaDia
{
    public string Cliente { get; set; } = string.Empty;

    public int CreditoId { get; set; }

    public int Semana { get; set; }

    public decimal Monto { get; set; }

    public bool Pagado { get; set; }

    public bool Vencida { get; set; }
}

// Reporte financiero.
public class ReporteFinanciero
{
    public decimal TotalCobrado { get; set; }

    public int CuotasPagadas { get; set; }

    public decimal InteresesCobrados { get; set; }

    public int CreditosActivos { get; set; }

    public decimal SaldoPorCobrar { get; set; }

    public int ClientesMorosos { get; set; }

    public int CuotasVencidas { get; set; }

    public decimal MontoVencido { get; set; }

    public int CreditosOtorgados { get; set; }

    public decimal CapitalOtorgado { get; set; }

    public List<ReporteMes> Meses { get; set; } = new();

    public List<Movimiento> Actividad { get; set; } = new();
}

public class ReporteMes
{
    public int Anio { get; set; }

    public int Mes { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public decimal Cobrado { get; set; }

    public decimal Intereses { get; set; }

    public int CreditosOtorgados { get; set; }

    public decimal MontoOtorgado { get; set; }

    // Cuotas que vencían en el mes (hasta hoy) y cuántas se pagaron.
    public int CuotasExigibles { get; set; }

    public int CuotasExigiblesPagadas { get; set; }

    // Porcentaje de cumplimiento; null si en el mes no venció ninguna cuota.
    public double? Cumplimiento { get; set; }
}
