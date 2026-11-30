using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using CineNova.Models;
using CineNova.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace CineNova.Controllers;

public class AccountController(Store store) : Controller
{
    const int MinPasswordLength = 8;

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
        var user = store.Authenticate(email ?? "", password ?? "");
        if (user == null)
        {
            ViewBag.Error = "Correo o contraseña incorrectos";
            ViewBag.ReturnUrl = returnUrl; // se conserva para el siguiente intento
            return View();
        }

        await SignIn(user);

        // Solo se redirige a direcciones del propio sitio (evita redirecciones maliciosas).
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : "/");
    }

    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(string? name, string? email, string? password)
    {
        name = name?.Trim() ?? "";
        email = email?.Trim() ?? "";
        password ??= "";

        bool valid = name.Length is > 0 and <= 100
                     && new EmailAddressAttribute().IsValid(email)
                     && password.Length >= MinPasswordLength;
        if (!valid)
        {
            ViewBag.Error = $"Ingresá un nombre, correo válido y contraseña de al menos {MinPasswordLength} caracteres.";
            return View();
        }

        if (!store.Register(name, email, password))
        {
            ViewBag.Error = "Ese correo ya está registrado";
            return View();
        }

        await SignIn(store.FindUser(email)!);
        return RedirectToAction("Index", "Home");
    }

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
