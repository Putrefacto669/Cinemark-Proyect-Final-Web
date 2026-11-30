using System.Security.Claims;
using CineNova.Models;
using CineNova.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CineNova.Controllers;

/// <summary>
/// Panel de administración (solo rol "Admin"). El controlador está dividido en
/// varios archivos parciales, uno por sección:
///   AdminController.cs          → Dashboard, compras y usuarios
///   AdminController.Movies.cs   → Películas
///   AdminController.Shows.cs    → Funciones
///   AdminController.Theaters.cs → Cines
///   AdminController.Snacks.cs   → Dulcería
/// </summary>
[Authorize(Roles = "Admin")]
public partial class AdminController : Controller
{
    readonly Store store;
    readonly ImageStorage images;

    public AdminController(Store store, ImageStorage images)
    {
        this.store = store;
        this.images = images;
    }

    int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // =====================================================================
    // Dashboard
    // =====================================================================

    public IActionResult Index()
    {
        var orders = store.AllOrders();
        var shows = store.Shows;
        var movies = store.Movies;
        var theaters = store.Theaters;
        var snacks = store.Snacks;
        var showById = shows.ToDictionary(s => s.Id);

        decimal snackSales = orders.Sum(o => o.Snacks.Sum(x => (snacks.FirstOrDefault(s => s.Id == x.Key)?.Price ?? 0) * x.Value));

        var model = new DashboardViewModel
        {
            TotalSales = orders.Sum(o => o.Total),
            TicketsSold = orders.Sum(o => o.Seats.Count),
            OrdersCount = orders.Count,
            UsersCount = store.Users.Count,
            MoviesShowing = movies.Count(m => m.IsBookable),
            UpcomingShows = shows.Count(s => s.Starts > DateTime.Now),
            TicketSales = orders.Sum(o => showById.TryGetValue(o.ShowtimeId, out var s) ? s.Price * o.Seats.Count : 0),
            SnackSales = snackSales,

            // Ventas de los últimos 7 días (incluye hoy).
            SalesByDay = Enumerable.Range(0, 7)
                .Select(i => DateTime.Today.AddDays(i - 6))
                .Select(day => (day, orders.Where(o => o.Created.Date == day).Sum(o => o.Total)))
                .ToList(),

            TopMovies = movies
                .Select(m =>
                {
                    var movieOrders = orders.Where(o => showById.TryGetValue(o.ShowtimeId, out var s) && s.MovieId == m.Id).ToList();
                    return (m, movieOrders.Sum(o => o.Seats.Count), movieOrders.Sum(o => o.Total));
                })
                .Where(x => x.Item2 > 0)
                .OrderByDescending(x => x.Item2)
                .Take(5)
                .ToList(),

            SalesByTheater = theaters
                .Select(t =>
                {
                    var theaterOrders = orders.Where(o => showById.TryGetValue(o.ShowtimeId, out var s) && s.TheaterId == t.Id).ToList();
                    return (t, theaterOrders.Sum(o => o.Seats.Count), theaterOrders.Sum(o => o.Total));
                })
                .ToList(),

            TopSnacks = snacks
                .Select(s => (s, orders.Sum(o => o.Snacks.TryGetValue(s.Id, out var q) ? q : 0)))
                .Where(x => x.Item2 > 0)
                .OrderByDescending(x => x.Item2)
                .Take(5)
                .ToList(),

            RecentOrders = store.OrderRows(orders.Take(6)),
        };

        return View(model);
    }

    // =====================================================================
    // Compras
    // =====================================================================

    public IActionResult Orders(string? q)
    {
        var rows = store.OrderRows(store.AllOrders());
        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            rows = rows.Where(r =>
                    r.Order.Id.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || (r.User?.Email.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)
                    || (r.User?.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)
                    || (r.Movie?.Title.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }
        ViewBag.Query = q;
        ViewBag.Snacks = store.Snacks;
        return View(rows);
    }

    // =====================================================================
    // Usuarios
    // =====================================================================

    public IActionResult Users()
    {
        var orders = store.AllOrders();
        ViewBag.Stats = store.Users.ToDictionary(
            u => u.Id,
            u => (Orders: orders.Count(o => o.UserId == u.Id), Spent: orders.Where(o => o.UserId == u.Id).Sum(o => o.Total)));
        ViewBag.CurrentUserId = CurrentUserId;
        return View(store.Users.OrderBy(u => u.Id).ToList());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SetAdmin(int id, bool admin)
    {
        if (id == CurrentUserId)
        {
            TempData["Error"] = "No podés cambiar tu propio rol.";
            return RedirectToAction("Users");
        }

        var (ok, error) = store.SetAdmin(id, admin);
        if (ok) TempData["Message"] = admin ? "El usuario ahora es administrador." : "Se quitó el rol de administrador.";
        else TempData["Error"] = error;
        return RedirectToAction("Users");
    }
}
