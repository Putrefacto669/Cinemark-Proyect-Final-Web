using System.Security.Claims;
using CineNova.Models;
using CineNova.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CineNova.Controllers;

/// <summary>
/// Compra de boletos en 4 pasos:
/// 1. Elegir función (Index) → 2. Butacas y 3. Dulcería (Seats) → 4. Confirmación (Ticket).
/// </summary>
public class BookingController(Store store, EmailSender mailer) : Controller
{
    int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Paso 1: buscar funciones por cine, película y fecha. No requiere sesión.</summary>
    public IActionResult Index(int? theaterId, int? movieId, DateTime? date)
    {
        var dates = Enumerable.Range(0, 7).Select(d => DateTime.Today.AddDays(d)).ToList();
        var selectedDate = date?.Date is DateTime d && dates.Contains(d) ? d : DateTime.Today;

        var theaters = store.Theaters;
        var movies = store.Movies.Where(m => m.IsBookable).ToList();

        var shows = store.Shows
            .Where(s => s.Starts.Date == selectedDate && s.Starts > DateTime.Now)
            .Where(s => theaterId == null || s.TheaterId == theaterId)
            .Where(s => movieId == null || s.MovieId == movieId)
            .OrderBy(s => s.Starts)
            .ToList();

        var model = new BookingSearchViewModel
        {
            Theaters = theaters,
            Movies = movies,
            TheaterId = theaterId,
            MovieId = movieId,
            Date = selectedDate,
            Dates = dates,
            Results = movies
                .Select(m => (Movie: m, Theaters: theaters
                    .Select(t => (Theater: t, Shows: shows.Where(s => s.MovieId == m.Id && s.TheaterId == t.Id).ToList()))
                    .Where(x => x.Shows.Any())
                    .ToList()))
                .Where(x => x.Theaters.Any())
                .ToList(),
        };
        return View(model);
    }

    /// <summary>Pasos 2 y 3: butacas y dulcería para una función.</summary>
    [Authorize]
    public IActionResult Seats(int id)
    {
        var show = store.Shows.FirstOrDefault(x => x.Id == id);
        if (show == null || show.Starts < DateTime.Now) return NotFound();

        ViewBag.Movie = store.Movies.First(x => x.Id == show.MovieId);
        ViewBag.Theater = store.Theaters.First(x => x.Id == show.TheaterId);
        ViewBag.Taken = store.Taken(id);
        ViewBag.Snacks = store.ActiveSnacks;
        return View(show);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Buy(int showId, string? seats, string? coupon)
    {
        var selectedSeats = (seats ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        // Cada producto llega en un campo "snack{Id}", así funciona con cualquier cantidad de productos.
        var snacks = new Dictionary<int, int>();
        foreach (var snack in store.ActiveSnacks)
        {
            if (int.TryParse(Request.Form[$"snack{snack.Id}"], out int quantity))
                snacks[snack.Id] = quantity;
        }

        var (order, error) = store.Buy(CurrentUserId, showId, selectedSeats, snacks, coupon ?? "");
        if (order == null)
        {
            TempData["Error"] = error;
            return RedirectToAction("Seats", new { id = showId });
        }

        // La compra ya está guardada; si el correo falla, el comprobante sigue disponible en la web.
        TempData["EmailSent"] = await SendPurchaseEmail(order);
        return RedirectToAction("Ticket", new { id = order.Id });
    }

    /// <summary>Envía al cliente el correo con los datos de su compra.</summary>
    async Task<bool> SendPurchaseEmail(Order order)
    {
        var user = store.FindUser(CurrentUserId);
        var show = store.Shows.FirstOrDefault(s => s.Id == order.ShowtimeId);
        if (user == null || show == null) return false;

        var movie = store.Movies.First(m => m.Id == show.MovieId);
        var theater = store.Theaters.First(t => t.Id == show.TheaterId);
        var (subject, html, text) = EmailTemplates.PurchaseConfirmation(user, order, show, movie, theater, store.Snacks);
        return await mailer.SendAsync(user.Email, subject, html, text);
    }

    /// <summary>Paso 4: comprobante de una compra (solo del usuario que la hizo).</summary>
    [Authorize]
    public IActionResult Ticket(string id)
    {
        var order = store.Orders(CurrentUserId).FirstOrDefault(x => x.Id == id);
        if (order == null) return NotFound();

        var show = store.Shows.First(x => x.Id == order.ShowtimeId);
        ViewBag.Show = show;
        ViewBag.Movie = store.Movies.First(x => x.Id == show.MovieId);
        ViewBag.Theater = store.Theaters.First(x => x.Id == show.TheaterId);
        ViewBag.Snacks = store.Snacks;
        return View(order);
    }

    /// <summary>Historial de compras del usuario.</summary>
    [Authorize]
    public IActionResult History()
    {
        return View(store.OrderRows(store.Orders(CurrentUserId)));
    }
}
