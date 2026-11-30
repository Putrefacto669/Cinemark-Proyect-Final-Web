using CineNova.Models;
using Microsoft.AspNetCore.Mvc;

namespace CineNova.Controllers;

/// <summary>Administración de funciones (horarios).</summary>
public partial class AdminController
{
    public IActionResult Shows(int? theaterId, int? movieId, DateTime? date)
    {
        var selectedDate = date?.Date ?? DateTime.Today;
        var shows = store.Shows
            .Where(s => s.Starts.Date == selectedDate)
            .Where(s => theaterId == null || s.TheaterId == theaterId)
            .Where(s => movieId == null || s.MovieId == movieId)
            .OrderBy(s => s.Starts).ThenBy(s => s.TheaterId)
            .ToList();

        ViewBag.Movies = store.Movies;
        ViewBag.Theaters = store.Theaters;
        ViewBag.Sold = store.SoldByShow();
        ViewBag.TheaterId = theaterId;
        ViewBag.MovieId = movieId;
        ViewBag.Date = selectedDate;
        return View(shows);
    }

    /// <summary>Programa una nueva función.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult AddShow(int movieId, int theaterId, string? room, string? format, DateTime starts, decimal price)
    {
        room = room?.Trim() ?? "";
        bool valid = store.Movies.Any(x => x.Id == movieId)
                     && store.Theaters.Any(x => x.Id == theaterId)
                     && room.Length is > 0 and <= 50
                     && ShowFormat.All.Contains(format)
                     && starts > DateTime.Now
                     && price is > 0 and <= 10_000;
        if (!valid)
        {
            TempData["Error"] = "Revisá los datos de la función: la fecha debe ser futura y el precio mayor a cero.";
            return RedirectToAction("Shows");
        }

        store.AddShow(new Showtime { MovieId = movieId, TheaterId = theaterId, Room = room, Format = format!, Starts = starts, Price = price });
        TempData["Message"] = "Función agregada.";
        return RedirectToAction("Shows", new { date = starts.ToString("yyyy-MM-dd"), theaterId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteShow(int id, string? returnDate)
    {
        var (ok, error) = store.DeleteShow(id);
        if (ok) TempData["Message"] = "Función eliminada.";
        else TempData["Error"] = error;
        return RedirectToAction("Shows", new { date = returnDate });
    }
}
