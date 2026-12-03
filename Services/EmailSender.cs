using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;

namespace CineNova.Services;

/// <summary>Configuración de la sección "Email" (appsettings.json + user-secrets).</summary>
public class EmailOptions
{
    public string SmtpHost { get; set; } = "smtp.gmail.com";
    public int Port { get; set; } = 587;

    /// <summary>Cuenta de Gmail que envía los correos.</summary>
    public string User { get; set; } = "";

    /// <summary>Contraseña de aplicación de Google (16 letras). Nunca la contraseña normal.</summary>
    public string Password { get; set; } = "";

    public string FromName { get; set; } = "CineNova";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(User) && !string.IsNullOrWhiteSpace(Password);
}

/// <summary>
/// Envía correos por SMTP (Gmail). Si todavía no se configuró la cuenta, no
/// falla: escribe el correo en la consola del servidor para poder seguir probando.
/// </summary>
public class EmailSender(Microsoft.Extensions.Options.IOptions<EmailOptions> options, ILogger<EmailSender> logger)
{
    readonly EmailOptions settings = options.Value;

    public bool IsConfigured => settings.IsConfigured;

    /// <summary>Envía un correo. Devuelve true si se envió.</summary>
    public async Task<bool> SendAsync(string to, string subject, string html, string plainText)
    {
        if (!settings.IsConfigured)
        {
            logger.LogWarning(
                "Correo no configurado: no se envió \"{Subject}\" a {To}. Contenido:\n{Text}", subject, to, plainText);
            return false;
        }

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(settings.User, settings.FromName),
                Subject = subject,
                SubjectEncoding = Encoding.UTF8,
            };
            message.To.Add(to);

            // El correo lleva dos versiones del mismo contenido (multipart/alternative):
            // primero texto plano y al final HTML; el cliente de correo muestra la última que soporta.
            message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(plainText, Encoding.UTF8, MediaTypeNames.Text.Plain));
            message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(html, Encoding.UTF8, MediaTypeNames.Text.Html));

            using var client = new SmtpClient(settings.SmtpHost, settings.Port)
            {
                EnableSsl = true, // Gmail usa STARTTLS en el puerto 587
                Credentials = new NetworkCredential(settings.User, settings.Password),
                Timeout = 20_000,
            };
            await client.SendMailAsync(message);
            logger.LogInformation("Correo \"{Subject}\" enviado a {To}.", subject, to);
            return true;
        }
        catch (Exception ex) when (ex is SmtpException or InvalidOperationException or FormatException)
        {
            logger.LogError(ex, "No se pudo enviar el correo \"{Subject}\" a {To}.", subject, to);
            return false;
        }
    }
}
