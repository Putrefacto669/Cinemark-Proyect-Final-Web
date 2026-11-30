using CineNova.Models;
using Microsoft.AspNetCore.Mvc;

namespace CineNova.Controllers;

/// <summary>Administración de cines y ubicaciones.</summary>
public partial class AdminController
{
    public IActionResult Theaters()
    {
        var shows = store.Shows;
        ViewBag.UpcomingShows = store.Theaters.ToDictionary(
            t => t.Id,
            t => shows.Count(s => s.TheaterId == t.Id && s.Starts > DateTime.Now));
        return View(store.Theaters);
    }

    [HttpGet]
    public IActionResult TheaterForm(int? id)
    {
        var theater = id.HasValue ? store.Theaters.FirstOrDefault(t => t.Id == id.Value) : new Theater();
        return theater == null ? NotFound() : View(theater);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6_000_000)]
    public async Task<IActionResult> SaveTheater(Theater theater, string? servicesText, IFormFile? imageFile)
    {
        var original = theater.Id > 0 ? store.Theaters.FirstOrDefault(t => t.Id == theater.Id) : null;
        if (theater.Id > 0 && original == null) return NotFound();

        theater.Name = theater.Name?.Trim() ?? "";
        theater.City = theater.City?.Trim() ?? "";
        theater.Address = theater.Address?.Trim() ?? "";
        theater.Description = theater.Description?.Trim() ?? "";
        theater.Hours = theater.Hours?.Trim() ?? "";
        theater.Email = theater.Email?.Trim() ?? "";
        theater.MapQuery = theater.MapQuery?.Trim() ?? "";
        theater.Formats = (theater.Formats ?? new()).Where(f => ShowFormat.All.Contains(f)).Distinct().ToList();

        // Los servicios se escriben uno por línea o separados por comas.
        theater.Services = (servicesText ?? "")
            .Split(new[] { '\n', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Take(12)
            .ToList();

        if (theater.Name.Length is 0 or > 100 || theater.City.Length is 0 or > 60 || theater.Address.Length is 0 or > 250)
            ModelState.AddModelError("", "El nombre, la ciudad y la dirección son obligatorios.");
        if (theater.Rooms is < 1 or > 40)
            ModelState.AddModelError("", "La cantidad de salas debe estar entre 1 y 40.");
        if (!theater.Formats.Any())
            ModelState.AddModelError("", "Seleccioná al menos un formato de proyección.");

        if (!ModelState.IsValid)
        {
            ViewBag.ServicesText = servicesText;
            return View("TheaterForm", theater);
        }

        try
        {
            theater.Image = await images.SaveAsync(imageFile, theater.Image, original?.Image, "theaters");
        }
        catch (InvalidOperationException e)
        {
            ModelState.AddModelError("", e.Message);
            ViewBag.ServicesText = servicesText;
            return View("TheaterForm", theater);
        }

        store.SaveTheater(theater);
        TempData["Message"] = $"Cine \"{theater.Name}\" guardado.";
        return RedirectToAction("Theaters");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteTheater(int id)
    {
        var (ok, error) = store.DeleteTheater(id);
        if (ok) TempData["Message"] = "Cine eliminado.";
        else TempData["Error"] = error;
        return RedirectToAction("Theaters");
    }
}
