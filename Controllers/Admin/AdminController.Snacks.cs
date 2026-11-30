using CineNova.Models;
using Microsoft.AspNetCore.Mvc;

namespace CineNova.Controllers;

/// <summary>Administración de la dulcería (combos y productos).</summary>
public partial class AdminController
{
    public IActionResult Snacks()
    {
        var orders = store.AllOrders();
        ViewBag.Sold = store.Snacks.ToDictionary(
            s => s.Id,
            s => orders.Sum(o => o.Snacks.TryGetValue(s.Id, out var q) ? q : 0));
        return View(store.Snacks.OrderBy(s => Array.IndexOf(SnackCategory.All, s.Category)).ThenBy(s => s.Name).ToList());
    }

    [HttpGet]
    public IActionResult SnackForm(int? id)
    {
        var snack = id.HasValue ? store.Snacks.FirstOrDefault(s => s.Id == id.Value) : new Snack();
        return snack == null ? NotFound() : View(snack);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6_000_000)]
    public async Task<IActionResult> SaveSnack(Snack snack, IFormFile? imageFile)
    {
        var original = snack.Id > 0 ? store.Snacks.FirstOrDefault(s => s.Id == snack.Id) : null;
        if (snack.Id > 0 && original == null) return NotFound();

        snack.Name = snack.Name?.Trim() ?? "";
        snack.Description = snack.Description?.Trim() ?? "";
        snack.Emoji = string.IsNullOrWhiteSpace(snack.Emoji) ? "🍿" : snack.Emoji.Trim();

        if (snack.Name.Length is 0 or > 80)
            ModelState.AddModelError("", "El nombre es obligatorio (máximo 80 caracteres).");
        if (!SnackCategory.All.Contains(snack.Category))
            ModelState.AddModelError("", "Seleccioná una categoría válida.");
        if (snack.Price is <= 0 or > 10_000)
            ModelState.AddModelError("", "El precio debe ser mayor a cero.");
        if (snack.Emoji.Length > 8)
            ModelState.AddModelError("", "El emoji debe ser un solo símbolo.");

        if (!ModelState.IsValid) return View("SnackForm", snack);

        try
        {
            snack.Image = await images.SaveAsync(imageFile, snack.Image, original?.Image, "snacks");
        }
        catch (InvalidOperationException e)
        {
            ModelState.AddModelError("", e.Message);
            return View("SnackForm", snack);
        }

        store.SaveSnack(snack);
        TempData["Message"] = $"Producto \"{snack.Name}\" guardado.";
        return RedirectToAction("Snacks");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteSnack(int id)
    {
        TempData["Message"] = store.DeleteSnack(id);
        return RedirectToAction("Snacks");
    }
}
