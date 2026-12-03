# CineNova · ASP.NET Core MVC (.NET 8) + SQL Server

Sistema web de cines: cartelera, cines y ubicaciones, dulcería, compra de boletos
en 4 pasos (función → butacas → dulcería → confirmación) y panel de administración.

## Requisitos
- .NET SDK 8
- SQL Server (LocalDB, Express o Developer) y SQL Server Management Studio

## Puesta en marcha
1. **Crear la base de datos:** abrí `Database/CineNova.sql` en SQL Server Management Studio,
   conectate a tu servidor y ejecutalo (F5). Crea la base `CineNova`, sus tablas y los datos iniciales.
2. **Revisar la cadena de conexión** en `appsettings.json`:
   ```json
   "ConnectionStrings": {
     "CineNova": "Server=(localdb)\\MSSQLLocalDB;Database=CineNova;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
   }
   ```
   Si usás otro servidor, cambiá solo la parte `Server=`. Por ejemplo `Server=localhost` o `Server=.\\SQLEXPRESS`.
3. **Configurar Gmail** para enviar los correos (ver abajo).
4. En una terminal dentro de la carpeta del proyecto: `dotnet run` y abrí la URL que aparece.

¿La base ya existía de una versión anterior? Ejecutá `Database/02_confirmacion_correo.sql` una vez; no borra datos.

Administrador (es el único; la base de datos no permite otro): `admin@cinenova.local` / `Admin123!` · Cupón: `CINE10` (10 % de descuento).

## Correos con Gmail
La aplicación envía dos correos:
- **Confirmación de cuenta:** al registrarse llega un enlace (válido 24 horas). Sin confirmarlo no se puede iniciar sesión.
- **Confirmación de compra:** código, película, cine y dirección, sala, formato, fecha y hora, butacas, combos, cupón y total.

Para configurarlo:
1. En la cuenta de Google que va a enviar los correos, activá la **verificación en 2 pasos**.
2. Entrá a <https://myaccount.google.com/apppasswords>, creá una **contraseña de aplicación** (por ejemplo "CineNova") y copiá las 16 letras.
3. En la carpeta del proyecto, guardá los datos con *user-secrets* (quedan en tu usuario de Windows, **no** en el proyecto ni en GitHub):
   ```powershell
   dotnet user-secrets set "Email:User" "tucuenta@gmail.com"
   dotnet user-secrets set "Email:Password" "las16letrassinespacios"
   ```
4. Reiniciá la aplicación.

Si Gmail no está configurado, la aplicación sigue funcionando y escribe el contenido de los correos
(incluido el enlace de confirmación) en la consola donde corre `dotnet run`.

## Base de datos
| Tabla | Contenido |
|---|---|
| `Movies` | Películas, estado, imágenes y tráiler |
| `Theaters` | Cines, dirección, horario; `Formats` y `Services` guardan listas en JSON |
| `Showtimes` | Funciones (película + cine + fecha, sala, formato y precio) |
| `Snacks` | Productos y combos de dulcería |
| `Users` | Usuarios (contraseña cifrada con `PasswordHasher` de ASP.NET Core), confirmación de correo. El índice filtrado `UQ_Users_SingleAdmin` permite un solo administrador |
| `Orders` | Compras |
| `OrderSeats` | Butacas de cada compra. La restricción única `(ShowtimeId, Seat)` impide vender dos veces la misma butaca |
| `OrderItems` | Productos de dulcería de cada compra, con el precio al momento de la venta |

Vistas para reportes: `vw_VentasPorPelicula` y `vw_OcupacionFunciones`. Al final del script hay consultas de ejemplo.

La aplicación genera automáticamente las funciones de los próximos 7 días para las películas
"En cartelera" o "En estreno".

## Estructura del código
- `Data/CineNovaContext.cs`: conexión con Entity Framework Core y relación tablas ↔ clases.
- `Services/Store.cs`: todas las consultas y operaciones sobre la base de datos.
- `Services/EmailSender.cs` y `Services/EmailTemplates.cs`: envío por SMTP de Gmail y contenido de los correos.
- `Controllers/`: sitio público (`Home`, `Theaters`, `Snacks`, `Booking`, `Account`) y panel en `Controllers/Admin/`.
- `Views/`: vistas Razor; el panel usa `Views/Shared/_AdminLayout.cshtml`.

**Limitaciones:** es un proyecto académico. No hay pagos reales ni códigos QR.
