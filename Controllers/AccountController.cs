using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using CineNova.Models;
using CineNova.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace CineNova.Controllers;

/// <summary>
/// Inicio de sesión, registro y confirmación del correo.
/// Las cuentas nuevas siempre son de cliente y no pueden iniciar sesión hasta
/// confirmar su correo con el enlace que reciben.
/// </summary>
public class AccountController(Store store, EmailSender mailer) : Controller
{
    const int MinPasswordLength = 8;

    // =====================================================================
    // Iniciar sesión
    // =====================================================================

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string? email, string? password, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl; // se conserva para el siguiente intento
        var user = store.Authenticate(email ?? "", password ?? "");
        if (user == null)
        {
            ViewBag.Error = "Correo o contraseña incorrectos";
            return View();
        }

        if (!user.EmailConfirmed && !user.Admin)
        {
            ViewBag.Error = "Todavía no confirmaste tu correo. Revisá tu bandeja de entrada (y la carpeta de spam).";
            ViewBag.UnconfirmedEmail = user.Email;
            return View();
        }

        await SignIn(user);

        // Solo se redirige a direcciones del propio sitio (evita redirecciones maliciosas).
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : "/");
    }

    // =====================================================================
    // Crear cuenta
    // =====================================================================

    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(string? name, string? email, string? password, string? confirmPassword)
    {
        name = name?.Trim() ?? "";
        email = email?.Trim() ?? "";
        password ??= "";
        ViewBag.Name = name;
        ViewBag.Email = email;

        bool valid = name.Length is > 0 and <= 100
                     && email.Length <= 150
                     && new EmailAddressAttribute().IsValid(email)
                     && password.Length >= MinPasswordLength;
        if (!valid)
        {
            ViewBag.Error = $"Ingresá un nombre, un correo válido y una contraseña de al menos {MinPasswordLength} caracteres.";
            return View();
        }
        if (password != confirmPassword)
        {
            ViewBag.Error = "Las contraseñas no coinciden.";
            return View();
        }

        var result = store.Register(name, email, password);
        if (result == null)
        {
            ViewBag.Error = "Ese correo ya está registrado. Iniciá sesión o reenviá el correo de confirmación.";
            return View();
        }

        bool sent = await SendConfirmation(result.Value.user, result.Value.token);
        return RedirectToAction("CheckEmail", new { email, sent });
    }

    /// <summary>Página "Revisá tu correo" que se muestra después de registrarse.</summary>
    [HttpGet]
    public IActionResult CheckEmail(string? email, bool sent = true)
    {
        ViewBag.Email = email;
        ViewBag.Sent = sent;
        ViewBag.EmailConfigured = mailer.IsConfigured;
        return View();
    }

    /// <summary>Vuelve a enviar el correo de confirmación.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendConfirmation(string? email)
    {
        email = email?.Trim() ?? "";
        var result = store.NewConfirmationToken(email);
        bool sent = result != null && await SendConfirmation(result.Value.user, result.Value.token);

        // Siempre se muestra la misma página, exista o no la cuenta, para no revelar qué correos están registrados.
        return RedirectToAction("CheckEmail", new { email, sent = result == null || sent });
    }

    /// <summary>Enlace que llega por correo: confirma la cuenta e inicia sesión.</summary>
    [HttpGet]
    public async Task<IActionResult> ConfirmEmail(int userId, string? token)
    {
        var user = string.IsNullOrEmpty(token) ? null : store.ConfirmEmail(userId, token);
        if (user == null)
        {
            ViewBag.Error = "El enlace de confirmación no es válido o ya venció. Iniciá sesión para pedir uno nuevo.";
            return View("Login");
        }

        await SignIn(user);
        TempData["Welcome"] = $"¡Listo, {user.Name}! Tu correo quedó confirmado.";
        return RedirectToAction("Index", "Home");
    }

    async Task<bool> SendConfirmation(UserRecord user, string token)
    {
        // Dirección completa (con http://localhost:puerto) para que funcione desde el correo.
        string link = Url.Action("ConfirmEmail", "Account", new { userId = user.Id, token }, Request.Scheme)!;
        var (subject, html, text) = EmailTemplates.ConfirmAccount(user.Name, link);
        return await mailer.SendAsync(user.Email, subject, html, text);
    }

    // =====================================================================
    // Cerrar sesión
    // =====================================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    /// <summary>Crea la cookie de sesión con los datos y el rol del usuario.</summary>
    async Task SignIn(UserRecord user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Admin ? "Admin" : "User"),
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    }
}
