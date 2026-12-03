# Crédito Ámbar

Sistema web cliente-servidor para administrar una financiera de préstamos personales: clientes, créditos, garantías, avales y pagos semanales, con un portal para que cada cliente consulte y pague sus préstamos.

Proyecto final de la materia **Cliente-Servidor** — Instituto Tecnológico Superior de Monclova.

- **Integrantes:** Caleb Jaaziel Flores Aguilar y Leonardo Daniel Huerta Arriaga
- **Docente:** Homero Zertuche

## Arquitectura

El sistema sigue el modelo cliente-servidor en tres niveles:

```
 Navegador (cliente)  ⇄  Servidor de aplicación (ASP.NET Core 8)  ⇄  Servidor de datos (PostgreSQL)
 Pantallas y              • Blazor Server: interfaz                  Base CreditoAmbarDB
 acciones del usuario     • API REST: reglas de negocio y seguridad
                          • Entity Framework Core: acceso a datos
```

Cada operación viaja como una petición HTTP con datos JSON y el token JWT de la sesión. El servidor valida el token y los permisos, aplica las reglas de negocio y solo entonces ejecuta el `INSERT`, `UPDATE`, `DELETE` o `SELECT` en PostgreSQL. La interfaz nunca accede directamente a la base de datos.

## Tecnologías

| Capa | Tecnología |
|---|---|
| Lenguaje y plataforma | C# sobre .NET 8 |
| Servidor y API | ASP.NET Core 8 (Minimal APIs) |
| Interfaz | Blazor Server (Interactive Server), HTML, CSS y Bootstrap Icons |
| Acceso a datos | Entity Framework Core 8 + Npgsql |
| Base de datos | PostgreSQL 18 (base en memoria como respaldo) |
| Autenticación | JWT con roles `Admin` y `Cliente` |
| Contraseñas | `PasswordHasher` de ASP.NET Core Identity (PBKDF2) |
| Sesión en el navegador | Blazored.LocalStorage |

## Funcionalidad

**Administrador**

- **Clientes:** alta, consulta con búsqueda, modificación y baja (no se permite eliminar clientes con créditos).
- **Créditos:** registro, edición mientras están pendientes, aprobación o rechazo y baja si no tienen pagos. Al aprobar se genera el calendario de cuotas semanales (interés del 20 %).
- **Garantías y avales:** alta, consulta, modificación y baja, ligados a un crédito.
- **Pagos:** registro de cuotas en orden; el saldo baja y el crédito pasa a *Liquidado* al pagar la última.
- **Dashboard:** préstamos activos, capital prestado, cobranza de la semana, clientes morosos, últimos movimientos y calendario de vencimientos.
- **Reportes:** cobranza mensual, intereses, créditos otorgados y cumplimiento por periodo, con impresión o guardado en PDF.

**Cliente**

- Registro propio desde la pantalla de inicio de sesión.
- Panel con su saldo y su próximo pago.
- Solicitud de préstamos, consulta de sus préstamos y pagos, y pago de la siguiente cuota.

**Seguridad**

- Todas las rutas de la API, excepto el inicio de sesión y el registro, requieren token.
- Las rutas administrativas exigen el rol `Admin`; un cliente solo puede ver y pagar sus propios créditos.
- La sesión se valida en el servidor, por lo que modificar el rol guardado en el navegador no da acceso.
- Las contraseñas se guardan como hash.

## Requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- PostgreSQL (probado con la versión 18)
- Herramienta de Entity Framework: `dotnet tool install --global dotnet-ef`

## Instalación y ejecución

1. **Clonar el repositorio**

   ```bash
   git clone https://github.com/x-Kyleb/proyecto-cliente-servidor.git
   cd proyecto-cliente-servidor/CreditoAmbar.Client/CreditoAmbar.Client
   ```

2. **Configurar la conexión a PostgreSQL**

   En `appsettings.json`, reemplaza `TU_CONTRASENA` por la contraseña de tu usuario de PostgreSQL (y el usuario, si no es `postgres`):

   ```json
   "ConnectionStrings": {
     "PostgreConnection": "Host=localhost;Port=5432;Database=CreditoAmbarDB;Username=postgres;Password=TU_CONTRASENA"
   }
   ```

   Para no subir tu contraseña a git, puedes ponerla en `appsettings.Development.json`, que está excluido del repositorio y tiene prioridad al ejecutar en modo desarrollo.

3. **Crear la base de datos**

   ```bash
   dotnet ef database update
   ```

   Crea la base `CreditoAmbarDB` y aplica las nueve migraciones.

4. **Ejecutar**

   ```bash
   dotnet run --launch-profile http
   ```

   Abre <http://localhost:5200>. Si la base está vacía, al iniciar se cargan datos de demostración: un administrador, cinco clientes y varios meses de historial de créditos y pagos.

### Usuarios de demostración

| Rol | Usuario | Contraseña |
|---|---|---|
| Administrador | `admin` | `Admin2026!` |
| Cliente | `cliente1` | `Cliente2026!` |
| Clientes | `jramirez`, `mortiz`, `resparza`, `pvillarreal` | `Demo2026!` |

### Otras opciones

- **Acceso desde otra computadora de la red:** `dotnet run --launch-profile http --urls http://0.0.0.0:5200` y abrir `http://IP_DEL_SERVIDOR:5200`.
- **Sin PostgreSQL:** `dotnet run --launch-profile http -- --UseInMemoryDb=true` usa una base en memoria con los mismos datos de demostración (se pierden al detener el servidor).
- **Reiniciar la base a su estado inicial:** `dotnet ef database drop --force` y luego `dotnet ef database update`.

## API REST

| Método | Ruta | Acceso | Descripción |
|---|---|---|---|
| POST | `/api/login` | Público | Inicio de sesión; devuelve el token JWT |
| POST | `/api/registro` | Público | Registro de un cliente |
| GET, POST | `/api/clientes` | Admin | Consulta y alta de clientes |
| GET, PUT, DELETE | `/api/clientes/{id}` | Admin | Consulta, modificación y baja de un cliente |
| GET, POST | `/api/creditos` | Admin / Cliente (los suyos) | Consulta y solicitud de créditos |
| GET, PUT, DELETE | `/api/creditos/{id}` | Admin (GET también el dueño) | Consulta, edición y baja de un crédito |
| PUT | `/api/creditos/{id}/aprobar` · `/rechazar` | Admin | Aprobar (genera cuotas) o rechazar |
| GET, POST, PUT, DELETE | `/api/garantias`, `/api/avales` | Admin | CRUD de garantías y avales |
| GET | `/api/pagos` | Admin | Todas las cuotas |
| GET | `/api/pagos/cliente/{id}` | Admin / dueño | Cuotas de un cliente |
| PUT | `/api/pagos/pagar/{id}` | Admin / dueño | Pagar una cuota |
| GET | `/api/dashboard`, `/api/dashboard/alertas`, `/api/dashboard/calendario` | Admin | Indicadores del dashboard |
| GET | `/api/reportes?meses=` | Admin | Reporte financiero por mes |

## Estructura del proyecto

```
CreditoAmbar.Client/
├── CreditoAmbar.Client.sln
└── CreditoAmbar.Client/
    ├── Components/    Páginas y layouts de Blazor
    ├── Endpoints/     API REST (login, clientes, créditos, expediente, pagos, dashboard)
    ├── Models/        Entidades, AppDbContext y reglas de crédito
    ├── Services/      Contraseñas, sesión y JWT, pagos
    ├── Repositories/  Acceso a datos de clientes
    ├── Data/          Datos de demostración
    ├── Migrations/    Migraciones de Entity Framework
    └── wwwroot/       CSS, imágenes y archivos estáticos
```

## Documentación

- [`Proyecto_Final_CreditoAmbar.pdf`](Proyecto_Final_CreditoAmbar.pdf): documentación completa del proyecto final (arquitectura, modelo de datos, reglas, funcionalidad con capturas, API, seguridad, pruebas y guía de demostración).
- Avances anteriores: `Primer_Avance_CreditoAmbar`, `Segundo_Avance_CreditoAmbar`, `Tercer_Avance_CreditoAmbar` y `Etapa_Codificacion_CreditoAmbar`.
- [`Proyecto_Final_capturas/`](Proyecto_Final_capturas): capturas de pantalla del sistema.
