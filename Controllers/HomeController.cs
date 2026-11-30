using CineNova.Models;
using CineNova.Services;
using Microsoft.AspNetCore.Mvc;

namespace CineNova.Controllers;

public class HomeController(Store store) : Controller
{
    /// <summary>Página de inicio: banners, compra rápida, cartelera, cines, dulcería y promociones.</summary>
    public IActionResult Index()
    {
        var movies = store.Movies;
        var theaters = store.Theaters;

        ViewBag.Featured = movies
            .Where(m => m.IsBookable)
            .OrderBy(m => m.Status == MovieStatus.Premiere ? 0 : 1)
            .ThenByDescending(m => m.Id)
            .Take(4)
            .ToList();
        ViewBag.Theaters = theaters;
        ViewBag.Combos = store.ActiveSnacks.Where(s => s.Category == SnackCategory.Combos).Take(3).ToList();
        ViewBag.Dates = Enumerable.Range(0, 7).Select(d => DateTime.Today.AddDays(d)).ToList();
        ViewBag.TotalRooms = theaters.Sum(t => t.Rooms);
        ViewBag.Cities = theaters.Select(t => t.City).Distinct().Count();
        return View(movies);
    }

    /// <summary>Ficha de una película con sus funciones próximas.</summary>
    public IActionResult Movie(int id, int? theaterId, DateTime? date)
    {
        var movie = store.Movies.FirstOrDefault(x => x.Id == id);
        if (movie == null) return NotFound();

        var shows = store.Shows
            .Where(x => x.MovieId == id && x.Starts > DateTime.Now)
            .OrderBy(x => x.Starts)
            .ToList();

        var dates = shows.Select(s => s.Starts.Date).Distinct().Take(7).ToList();
        var selectedDate = date?.Date is DateTime d && dates.Contains(d) ? d : dates.FirstOrDefault();

        ViewBag.Dates = dates;
        ViewBag.Date = selectedDate;
        ViewBag.TheaterId = theaterId;
        ViewBag.Theaters = store.Theaters;
        ViewBag.Shows = shows.Where(s => s.Starts.Date == selectedDate && (theaterId == null || s.TheaterId == theaterId)).ToList();
        return View(movie);
    }

    /// <summary>Página de error amigable (errores del servidor y 404).</summary>
    public IActionResult Error(int? code)
    {
        ViewBag.Code = code ?? 500;
        return View();
    }
}
