using System.Globalization;
using System.Net;
using System.Text;
using CineNova.Models;

namespace CineNova.Services;

/// <summary>
/// Contenido de los correos (HTML con estilos en línea, que es lo que soportan
/// Gmail y otros clientes de correo, más una versión de texto plano).
/// </summary>
public static class EmailTemplates
{
    static readonly CultureInfo Es = new("es-NI");

    static string E(string? text) => WebUtility.HtmlEncode(text ?? "");

    static string Money(decimal value) => "C$ " + value.ToString("N2", Es);

    /// <summary>Marco común: cabecera roja con el logo, contenido y pie.</summary>
    static string Layout(string title, string body) => $"""
        <!doctype html>
        <html lang="es">
        <body style="margin:0;padding:0;background:#f4f5f8;font-family:Arial,Helvetica,sans-serif;color:#3b3f4c">
          <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#f4f5f8;padding:24px 12px">
            <tr><td align="center">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:560px;background:#ffffff;border-radius:14px;overflow:hidden">
                <tr><td style="background:#d71e3a;padding:22px 28px;color:#ffffff;font-size:22px;font-weight:900;letter-spacing:.5px">
                  &#10022; CINE<span style="color:#ffd6dc">NOVA</span>
                </td></tr>
                <tr><td style="padding:28px">
                  <h1 style="margin:0 0 14px;color:#1c1e29;font-size:22px">{E(title)}</h1>
                  {body}
                </td></tr>
                <tr><td style="padding:18px 28px;background:#12131a;color:#9ea1b0;font-size:12px">
                  CineNova &middot; Proyecto académico. Las compras son simuladas y no se realizó ningún cobro.
                </td></tr>
              </table>
            </td></tr>
          </table>
        </body>
        </html>
        """;

    static string Button(string url, string text) =>
        $"""<p style="margin:24px 0"><a href="{E(url)}" style="display:inline-block;background:#d71e3a;color:#ffffff;text-decoration:none;font-weight:700;padding:13px 26px;border-radius:999px">{E(text)}</a></p>""";

    // ---------------------------------------------------------------------
    // Confirmación de cuenta
    // ---------------------------------------------------------------------

    public static (string Subject, string Html, string Text) ConfirmAccount(string name, string link)
    {
        const string subject = "Confirmá tu cuenta de CineNova";

        string html = Layout($"¡Hola, {name}!", $"""
            <p style="margin:0 0 12px;line-height:1.6">Gracias por registrarte en CineNova. Para activar tu cuenta y empezar a comprar boletos, confirmá tu correo:</p>
            {Button(link, "Confirmar mi correo")}
            <p style="margin:0 0 8px;font-size:13px;color:#6b7080;line-height:1.5">El enlace vence en 24 horas. Si el botón no funciona, copiá esta dirección en tu navegador:</p>
            <p style="margin:0 0 16px;font-size:12px;word-break:break-all"><a href="{E(link)}" style="color:#d71e3a">{E(link)}</a></p>
            <p style="margin:0;font-size:13px;color:#6b7080">Si no creaste esta cuenta, ignorá este mensaje.</p>
            """);

        string text = $"""
            Hola, {name}:

            Gracias por registrarte en CineNova. Confirmá tu correo abriendo este enlace (vence en 24 horas):
            {link}

            Si no creaste esta cuenta, ignorá este mensaje.
            """;

        return (subject, html, text);
    }

    // ---------------------------------------------------------------------
    // Confirmación de compra
    // ---------------------------------------------------------------------

    public static (string Subject, string Html, string Text) PurchaseConfirmation(
        UserRecord user, Order order, Showtime show, Movie movie, Theater theater, IReadOnlyList<Snack> snacks)
    {
        string subject = $"Tus boletos para {movie.Title} · Código {order.Id}";
        string date = show.Starts.ToString("dddd dd 'de' MMMM 'de' yyyy", Es);
        string time = show.Starts.ToString("HH:mm", Es);
        string seats = string.Join(", ", order.Seats);

        // Detalle de la compra: boletos y cada producto de dulcería.
        var lines = new List<(string Label, decimal Amount)>
        {
            ($"{order.Seats.Count} × Boleto {show.Format} ({Money(show.Price)} c/u)", order.Seats.Count * show.Price),
        };
        foreach (var item in order.Items)
        {
            var snack = snacks.FirstOrDefault(s => s.Id == item.SnackId);
            lines.Add(($"{item.Quantity} × {snack?.Name ?? "Producto"} ({Money(item.UnitPrice)} c/u)", item.Quantity * item.UnitPrice));
        }
        decimal subtotal = lines.Sum(l => l.Amount);
        decimal discount = subtotal - order.Total;

        var rows = new StringBuilder();
        foreach (var (label, amount) in lines)
        {
            rows.Append($"""<tr><td style="padding:7px 0;border-bottom:1px solid #eef0f4">{E(label)}</td><td align="right" style="padding:7px 0;border-bottom:1px solid #eef0f4;white-space:nowrap">{Money(amount)}</td></tr>""");
        }
        if (discount > 0)
        {
            rows.Append($"""<tr><td style="padding:7px 0;color:#1f9d55">Cupón {E(order.Coupon)}</td><td align="right" style="padding:7px 0;color:#1f9d55;white-space:nowrap">− {Money(discount)}</td></tr>""");
        }

        static string Info(string label, string value) =>
            $"""<tr><td style="padding:6px 0;color:#6b7080;font-size:13px;width:120px;vertical-align:top">{label}</td><td style="padding:6px 0;color:#1c1e29;font-weight:700">{value}</td></tr>""";

        string html = Layout("¡Compra confirmada!", $"""
            <p style="margin:0 0 18px;line-height:1.6">Hola, {E(user.Name)}. Estos son los datos de tu compra. Presentá el código en la entrada de la sala.</p>

            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#d71e3a;border-radius:12px;color:#ffffff;margin-bottom:22px">
              <tr><td style="padding:16px 20px">
                <div style="font-size:12px;letter-spacing:2px;opacity:.85">CÓDIGO DE COMPRA</div>
                <div style="font-size:26px;font-weight:900;letter-spacing:3px">{E(order.Id)}</div>
              </td></tr>
            </table>

            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="margin-bottom:18px">
              {Info("Película", E(movie.Title))}
              {Info("Cine", E(theater.Name) + $"""<br><span style="font-weight:400;color:#6b7080;font-size:13px">{E(theater.Address)}</span>""")}
              {Info("Sala", $"{E(show.Room)} · {E(show.Format)}")}
              {Info("Fecha", E(date))}
              {Info("Hora", E(time))}
              {Info("Butacas", $"""<span style="color:#d71e3a">{E(seats)}</span>""")}
            </table>

            <h2 style="margin:0 0 8px;color:#1c1e29;font-size:16px">Detalle</h2>
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="font-size:14px">
              {rows}
              <tr><td style="padding:12px 0 0;font-weight:700;color:#1c1e29">Total</td><td align="right" style="padding:12px 0 0;font-size:20px;font-weight:900;color:#d71e3a;white-space:nowrap">{Money(order.Total)}</td></tr>
            </table>

            <p style="margin:24px 0 0;font-size:13px;color:#6b7080">Te recomendamos llegar 15 minutos antes. ¡Disfrutá la función!</p>
            """);

        var text = new StringBuilder();
        text.AppendLine($"Hola, {user.Name}. ¡Tu compra en CineNova está confirmada!");
        text.AppendLine();
        text.AppendLine($"Código de compra: {order.Id}");
        text.AppendLine($"Película: {movie.Title}");
        text.AppendLine($"Cine: {theater.Name} ({theater.Address})");
        text.AppendLine($"Sala: {show.Room} · {show.Format}");
        text.AppendLine($"Fecha y hora: {date}, {time}");
        text.AppendLine($"Butacas: {seats}");
        text.AppendLine();
        foreach (var (label, amount) in lines) text.AppendLine($"- {label}: {Money(amount)}");
        if (discount > 0) text.AppendLine($"- Cupón {order.Coupon}: −{Money(discount)}");
        text.AppendLine($"Total: {Money(order.Total)}");

        return (subject, html, text.ToString());
    }
}
