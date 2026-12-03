using CreditoAmbar.Models;

namespace CreditoAmbar.Services;

public class PagoService
{
    // Genera una cuota por semana. Los montos se redondean a centavos y la
    // última cuota absorbe la diferencia para que la suma sea el total exacto.
    public List<Pago> GenerarPagos(Credito credito)
    {
        var pagos = new List<Pago>();

        var pagoSemanal = Math.Round(credito.TotalPagar / credito.Semanas, 2);

        for (int i = 1; i <= credito.Semanas; i++)
        {
            var monto = i < credito.Semanas
                ? pagoSemanal
                : credito.TotalPagar - pagoSemanal * (credito.Semanas - 1);

            pagos.Add(new Pago
            {
                NumeroSemana = i,

                Monto = monto,

                FechaLimite =
                    DateTime.UtcNow.AddDays(i * 7),

                Pagado = false,

                Vencido = false,

                Multa = 0
            });
        }

        return pagos;
    }
}
