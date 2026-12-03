# Crédito Ambar

Crédito Ambar es una aplicación web desarrollada con **.NET 8** utilizando el framework **Blazor Web App (Interactive Server)** y **Minimal APIs**. Está diseñada para gestionar clientes, créditos y pagos, y proporciona un dashboard interactivo para el seguimiento de los préstamos.

## Tecnologías Principales

- **Framework:** .NET 8, ASP.NET Core
- **Interfaz de Usuario:** Blazor Server
- **Base de Datos:** PostgreSQL
- **ORM:** Entity Framework Core (`Npgsql.EntityFrameworkCore.PostgreSQL`)
- **Autenticación:** JWT (JSON Web Tokens)
- **Librerías Adicionales:** 
  - `Blazored.LocalStorage` (Manejo de LocalStorage en Blazor)
  - `MudBlazor`, `BootstrapBlazor`, `Blazorise` (Componentes UI)
  - `SweetAlert2` (Alertas)

## Estructura del Proyecto

El proyecto está organizado siguiendo las mejores prácticas de ASP.NET Core:

- **Components/:** Componentes de la interfaz gráfica de Blazor (Páginas, Layouts, etc.).
- **Data/:** Configuración del contexto de la base de datos (`AppDbContext`).
- **Endpoints/:** Definición de las Minimal APIs (Rutas para Autenticación, Clientes, Créditos, Pagos y Dashboard).
- **Interfaces/:** Contratos para la inyección de dependencias.
- **Models/:** Clases que representan las entidades del dominio de la aplicación.
- **Repositories/:** Lógica de acceso a datos encapsulada (ej. `ClienteRepository`).
- **Services/:** Lógica de negocio (ej. `PagoService`).
- **Migrations/:** Archivos de migración de Entity Framework Core para la base de datos.
- **wwwroot/:** Archivos estáticos como CSS, imágenes y JavaScript.

## Requisitos Previos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Servidor PostgreSQL en ejecución.

## Configuración y Ejecución

1. **Clonar el repositorio:**
   Si estás utilizando un sistema de control de versiones, clona este repositorio en tu máquina local.

2. **Configurar la Cadena de Conexión:**
   Abre el archivo `appsettings.json` o `appsettings.Development.json` y configura la cadena de conexión `PostgreConnection` para que apunte a tu servidor de base de datos PostgreSQL local. También asegúrate de configurar las variables del JWT (`Issuer`, `Audience`, `Key`).
   
   ```json
   "ConnectionStrings": {
     "PostgreConnection": "Host=localhost;Port=5432;Database=CreditoAmbar;Username=tu_usuario;Password=tu_contraseña"
   },
   "Jwt": {
     "Issuer": "TuIssuer",
     "Audience": "TuAudience",
     "Key": "TuClaveSecretaMuyLargaYSeguraParaElJWT123"
   }
   ```

3. **Aplicar Migraciones (Base de Datos):**
   Abre una terminal en la carpeta del proyecto y ejecuta el siguiente comando para crear las tablas en PostgreSQL:
   ```bash
   dotnet ef database update
   ```

4. **Ejecutar la Aplicación:**
   ```bash
   dotnet run
   ```
   La aplicación estará disponible en `https://localhost:7019` (o el puerto configurado).

## Arquitectura de Endpoints (Minimal APIs)

El archivo `Program.cs` mapea las siguientes APIs para uso interno y/o externo:
- `MapAuthEndpoints()`: Inicio de sesión y manejo de tokens JWT.
- `MapDashboardEndpoints()`: Métricas y datos de resumen.
- `MapClienteEndpoints()`: CRUD y operaciones con Clientes.
- `MapCreditoEndpoints()`: Gestión de Créditos asignados a clientes.
- `MapPagoEndpoints()`: Registro y seguimiento de Pagos.
