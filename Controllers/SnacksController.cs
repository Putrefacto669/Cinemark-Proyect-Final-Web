using CineNova.Services;
using Microsoft.AspNetCore.Mvc;

namespace CineNova.Controllers;

/// <summary>Sección pública "Dulcería" con el menú de combos y productos.</summary>
public class SnacksController(Store store) : Controller
{
    public IActionResult Index()
    {
        return View(store.ActiveSnacks);
    }
}
