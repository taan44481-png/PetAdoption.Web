using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetAdoption.Web.Data;
using PetAdoption.Web.Models;

namespace PetAdoption.Web.Controllers;

public class HomeController : Controller
{
    private readonly PetAdoptionContext _context;

    public HomeController(PetAdoptionContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var featuredPets = await _context.Pets
            .Where(p => p.Status != "Adopted")
            .OrderByDescending(p => p.CreatedAt)
            .Take(6)
            .ToListAsync();

        ViewBag.AvailableCount = await _context.Pets.CountAsync(p => p.Status == "Available");
        ViewBag.AdoptedCount = await _context.Pets.CountAsync(p => p.Status == "Adopted");

        return View(featuredPets);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}