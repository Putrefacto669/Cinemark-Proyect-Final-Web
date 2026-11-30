using CineNova.Models;
using CineNova.Services;
using Microsoft.AspNetCore.Mvc;

namespace CineNova.Controllers;

/// <summary>Administración de películas.</summary>
public partial class AdminController
{
    public IActionResult Movies()
    {
        var sold = store.SoldByShow();
        var shows = store.Shows;
        ViewBag.Tickets = store.Movies.ToDictionary(
            m => m.Id,
            m => shows.Where(s => s.MovieId == m.Id).Sum(s => sold.GetValueOrDefault(s.Id)));
        return View(store.Movies.OrderByDescending(x => x.Id).ToList());
    }

    /// <summary>Formulario para crear (sin id) o editar (con id) una película.</summary>
    [HttpGet]
    public IActionResult MovieForm(int? id)
    {
        var movie = id.HasValue ? store.Movies.FirstOrDefault(x => x.Id == id.Value) : new Movie();
        return movie == null ? NotFound() : View(movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(12_000_000)]
    public async Task<IActionResult> SaveMovie(Movie movie, IFormFile? posterFile, IFormFile? backdropFile)
    {
        var original = movie.Id > 0 ? store.Movies.FirstOrDefault(x => x.Id == movie.Id) : null;
        if (movie.Id > 0 && original == null) return NotFound();

        movie.Title = movie.Title?.Trim() ?? "";
        movie.Status = movie.Status?.Trim() ?? "";

        bool valid = !string.IsNullOrWhiteSpace(movie.Title)
                     && movie.Title.Length <= 180
                     && movie.Minutes is >= 1 and <= 600
                     && MovieStatus.All.Contains(movie.Status);
        if (!valid)
            ModelState.AddModelError("", "Revisá el título, duración y estado.");

        if (!string.IsNullOrWhiteSpace(movie.TrailerUrl) && YouTube.GetVideoId(movie.TrailerUrl) == null)
            ModelState.AddModelError("TrailerUrl", "Ingresá un enlace válido de YouTube.");

        if (!ModelState.IsValid) return View("MovieForm", movie);

        try
        {
            movie.Poster = await images.SaveAsync(posterFile, movie.Poster, original?.Poster, "movies");
            movie.Backdrop = await images.SaveAsync(backdropFile, movie.Backdrop, original?.Backdrop, "movies");
        }
        catch (InvalidOperationException e)
        {
            ModelState.AddModelError("", e.Message);
            return View("MovieForm", movie);
        }

        if (movie.Id == 0) store.AddMovie(movie);
        else store.UpdateMovie(movie);

        TempData["Message"] = $"Película \"{movie.Title}\" guardada correctamente.";
        return RedirectToAction("Movies");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteMovie(int id)
    {
        var (ok, error) = store.DeleteMovie(id);
        if (ok) TempData["Message"] = "Película eliminada.";
        else TempData["Error"] = error;
        return RedirectToAction("Movies");
    }
}
