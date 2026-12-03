using CreditoAmbar.Client.Models;
using CreditoAmbar.Models;
using CreditoAmbar.Services;

namespace CreditoAmbar.Data;

// Datos de prueba SOLO para la base en memoria (UseInMemoryDb=true).
// Incluyen historial de varios meses para que el dashboard, el calendario y
// los reportes muestren información realista durante la demostración.
// Credenciales de prueba:
//   Admin   -> usuario: admin    contraseña: Admin2026!
//   Cliente -> usuario: cliente1 contraseña: Cliente2026!
//   Demás clientes de ejemplo -> contraseña: Demo2026!
public static class DevSeed
{
    public static void Seed(AppDbContext db)
    {
        if (db.Usuarios.Any())
            return;

        db.Usuarios.Add(new Usuario
        {
            Nombre = "Administrador de Prueba",
            Username = "admin",
            Password = Contrasenas.Hash("Admin2026!"),
            Rol = "Admin"
        });

        var laura = Cliente("Laura Gutiérrez Treviño", "8661457823", "Col. Guadalupe, Monclova, Coah.", "cliente1", "Cliente2026!", 26.9080, -101.4210);
        var jorge = Cliente("Jorge Alberto Ramírez Salas", "8661234567", "Col. Guadalupe, Calle Juárez 214, Monclova, Coah.", "jramirez", "Demo2026!", 26.9120, -101.4180);
        var maria = Cliente("María Fernanda Ortiz Leal", "8669876543", "Col. Estancias, Av. Las Torres 88, Monclova, Coah.", "mortiz", "Demo2026!", 26.9300, -101.4330);
        var ricardo = Cliente("Ricardo Esparza Villarreal", "8665550192", "Col. Tecnológico, Calle Roble 31, Monclova, Coah.", "resparza", "Demo2026!", 26.8950, -101.4050);
        var patricia = Cliente("Patricia Villarreal Garza", "8667781122", "Col. Del Río, Calle Nogal 17, Monclova, Coah.", "pvillarreal", "Demo2026!", 26.9010, -101.4400);

        db.Clientes.AddRange(laura, jorge, maria, ricardo, patricia);
        db.SaveChanges();

        var hoy = DateTime.UtcNow;

        // Laura: al corriente, 6 de 10 cuotas pagadas.
        CreditoConHistorial(db, laura, 8000, 10, "Compra de refrigerador", hoy.AddDays(-45), pagadas: 6);

        // Jorge: 10 de 16 pagadas y dos cuotas vencidas (moroso).
        var cJorge = CreditoConHistorial(db, jorge, 12000, 16, "Mejoras al hogar", hoy.AddDays(-90), pagadas: 10);

        // María: un crédito ya liquidado y una solicitud en revisión.
        CreditoConHistorial(db, maria, 3000, 6, "Reparación de automóvil", hoy.AddDays(-150), pagadas: 6);
        var cMaria = Solicitud(db, maria, 15000, 12, "Equipo para negocio de repostería", hoy.AddDays(-2));

        // Ricardo: una solicitud rechazada y un crédito al corriente (un pago con retraso).
        var rechazado = Solicitud(db, ricardo, 40000, 20, "Compra de motocicleta", hoy.AddDays(-22));
        rechazado.Estado = ReglasCredito.EstadoRechazado;
        rechazado.SaldoPendiente = 0;
        CreditoConHistorial(db, ricardo, 6000, 8, "Herramienta para taller", hoy.AddDays(-30), pagadas: 4, diasRetraso: new() { [3] = 3 });

        // Patricia: crédito grande con 17 de 20 cuotas pagadas.
        var cPatricia = CreditoConHistorial(db, patricia, 20000, 20, "Ampliación de local comercial", hoy.AddDays(-120), pagadas: 17,
            diasRetraso: new() { [5] = 2, [11] = 1 });

        db.SaveChanges();

        db.Garantias.AddRange(
            new Garantia { CreditoId = cJorge.Id, Tipo = "Vehículo", Descripcion = "Nissan Versa 2019 color gris, serie 3N1CN7AD5KL812345", ValorEstimado = 145000, Estado = "Activa", Fotografias = string.Empty },
            new Garantia { CreditoId = cPatricia.Id, Tipo = "Inmueble", Descripcion = "Local comercial de 40 m² en Col. Del Río", ValorEstimado = 380000, Estado = "Activa", Fotografias = string.Empty },
            new Garantia { CreditoId = cMaria.Id, Tipo = "Electrodoméstico", Descripcion = "Horno industrial de convección, 2 años de uso", ValorEstimado = 28000, Estado = "En revisión", Fotografias = string.Empty });

        db.Avales.AddRange(
            new Aval { CreditoId = cJorge.Id, Nombre = "Carlos Mendoza Ruiz", Telefono = "8663344556", Direccion = "Col. Occidental, Calle Hidalgo 502, Monclova, Coah.", Relacion = "Compañero de trabajo" },
            new Aval { CreditoId = cMaria.Id, Nombre = "Patricia Leal Garza", Telefono = "8667781100", Direccion = "Col. Estancias, Av. Las Torres 90, Monclova, Coah.", Relacion = "Familiar" });

        db.SaveChanges();
    }

    private static Cliente Cliente(string nombre, string telefono, string direccion, string usuario, string password, double lat, double lng) => new()
    {
        Nombre = nombre,
        Telefono = telefono,
        Direccion = direccion,
        INE = "TEST000000",
        Username = usuario,
        Password = Contrasenas.Hash(password),
        Latitud = lat,
        Longitud = lng
    };

    private static Credito Solicitud(AppDbContext db, Cliente cliente, decimal monto, int semanas, string motivo, DateTime fecha)
    {
        var credito = new Credito
        {
            ClienteId = cliente.Id,
            MontoSolicitado = monto,
            Semanas = semanas,
            Interes = ReglasCredito.TasaInteres,
            TotalPagar = ReglasCredito.TotalAPagar(monto),
            PagoSemanal = ReglasCredito.PagoSemanal(monto, semanas),
            Estado = ReglasCredito.EstadoPendiente,
            Motivo = motivo,
            FechaInicio = fecha
        };

        credito.SaldoPendiente = credito.TotalPagar;

        db.Creditos.Add(credito);
        db.SaveChanges();

        return credito;
    }

    // Crédito aprobado en "aprobacion" con su calendario de cuotas (igual que
    // PagoService) y las primeras "pagadas" cuotas ya cubiertas.
    private static Credito CreditoConHistorial(AppDbContext db, Cliente cliente, decimal monto, int semanas, string motivo,
        DateTime aprobacion, int pagadas, Dictionary<int, int>? diasRetraso = null)
    {
        var credito = Solicitud(db, cliente, monto, semanas, motivo, aprobacion.AddDays(-2));
        credito.Estado = ReglasCredito.EstadoAprobado;

        var pagoSemanal = Math.Round(credito.TotalPagar / semanas, 2);
        decimal cobrado = 0;

        for (var i = 1; i <= semanas; i++)
        {
            var montoCuota = i < semanas ? pagoSemanal : credito.TotalPagar - pagoSemanal * (semanas - 1);
            var limite = aprobacion.AddDays(i * 7);
            var pagada = i <= pagadas;

            // Por defecto se paga entre 0 y 2 días antes del vencimiento.
            var retraso = diasRetraso is not null && diasRetraso.TryGetValue(i, out var d) ? d : -(i % 3);

            db.Pagos.Add(new Pago
            {
                CreditoId = credito.Id,
                NumeroSemana = i,
                Monto = montoCuota,
                FechaLimite = limite,
                Pagado = pagada,
                FechaPago = pagada ? limite.AddDays(retraso) : null
            });

            if (pagada)
                cobrado += montoCuota;
        }

        credito.SaldoPendiente = credito.TotalPagar - cobrado;

        if (pagadas >= semanas)
        {
            credito.SaldoPendiente = 0;
            credito.Estado = ReglasCredito.EstadoLiquidado;
        }

        db.SaveChanges();

        return credito;
    }
}
