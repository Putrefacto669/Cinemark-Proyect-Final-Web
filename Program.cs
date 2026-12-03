using System.Globalization;
using CineNova.Data;
using CineNova.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Datos privados (cuenta de Gmail) guardados con "dotnet user-secrets", fuera del repositorio.
builder.Configuration.AddUserSecrets<Program>(optional: true);

builder.Services.AddControllersWithViews(options =>
{
    // Con <Nullable> activado, ASP.NET Core trataría como obligatorio cada campo de texto
    // (por ejemplo, la URL del póster aunque se suba un archivo). Las validaciones reales
    // están escritas en cada controlador.
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
});

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/Login";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
    });

builder.Services.AddAuthorization();
builder.Services.AddAntiforgery();

// Base de datos SQL Server. La cadena de conexión está en appsettings.json.
var connectionString = builder.Configuration.GetConnectionString("CineNova")
    ?? throw new InvalidOperationException("Falta la cadena de conexión \"CineNova\" en appsettings.json.");
builder.Services.AddDbContextFactory<CineNovaContext>(options => options.UseSqlServer(connectionString));

builder.Services.AddSingleton<Store>();
builder.Services.AddSingleton<ImageStorage>();

// Correo por Gmail. La cuenta y la contraseña de aplicación se guardan con
// "dotnet user-secrets" (fuera del proyecto), nunca en appsettings.json.
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));
builder.Services.AddSingleton<EmailSender>();

var app = builder.Build();

// Verifica la conexión al iniciar y genera las funciones de los próximos días.
try
{
    app.Services.GetRequiredService<Store>().EnsureUpcomingShowtimes();
}
catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
{
    app.Logger.LogCritical(
        "No se pudo conectar a la base de datos. Ejecutá el script Database/CineNova.sql en SQL Server " +
        "y revisá la cadena de conexión en appsettings.json. Detalle: {Message}", ex.Message);
    throw;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

// Muestra una página amigable para 404 y otros códigos de estado.
app.UseStatusCodePagesWithReExecute("/Home/Error", "?code={0}");

// Fechas y números en español de Nicaragua (ej. "lun 30/11", "1,250.00").
var culture = new CultureInfo("es-NI");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(culture),
    SupportedCultures = new[] { culture },
    SupportedUICultures = new[] { culture },
});

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
