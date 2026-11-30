using CineNova.Services;
using Microsoft.AspNetCore.Mvc;

namespace CineNova.Controllers;

/// <summary>Sección pública "Cines": listado, ubicación y cartelera de cada complejo.</summary>
public class TheatersController(Store store) : Controller
{
    public IActionResult Index(string? city)
    {
        var theaters = store.Theaters;
        ViewBag.Cities = theaters.Select(t => t.City).Distinct().OrderBy(c => c).ToList();
        ViewBag.City = city;
        return View(string.IsNullOrEmpty(city) ? theaters : theaters.Where(t => t.City == city).ToList());
    }

    public IActionResult Details(int id, DateTime? date)
    {
        var theater = store.Theaters.FirstOrDefault(t => t.Id == id);
        if (theater == null) return NotFound();

        var selectedDate = date?.Date ?? DateTime.Today;
        if (selectedDate < DateTime.Today || selectedDate > DateTime.Today.AddDays(6)) selectedDate = DateTime.Today;

        var shows = store.Shows
            .Where(s => s.TheaterId == id && s.Starts.Date == selectedDate && s.Starts > DateTime.Now)
            .OrderBy(s => s.Starts)
            .ToList();

        // Películas con funciones ese día, cada una con sus horarios.
        ViewBag.Billboard = store.Movies
            .Select(m => (Movie: m, Shows: shows.Where(s => s.MovieId == m.Id).ToList()))
            .Where(x => x.Shows.Any())
            .ToList();
        ViewBag.Date = selectedDate;
        ViewBag.Dates = Enumerable.Range(0, 7).Select(d => DateTime.Today.AddDays(d)).ToList();
        return View(theater);
    }
}
