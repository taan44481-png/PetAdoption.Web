using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetAdoption.Web.Data;
using PetAdoption.Web.Models;

namespace PetAdoption.Web.Controllers;

public class PetsController : Controller
{
    private readonly PetAdoptionContext _context;
    private readonly IWebHostEnvironment _env;
    private static readonly string[] AllowedGenders = ["Đực", "Cái", "Chưa rõ"];
    private static readonly string[] AllowedStatuses = ["Available", "Pending", "Adopted"];

    public PetsController(PetAdoptionContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    public async Task<IActionResult> Index(string? species, string? district, string? gender, string? status)
    {
        var query = _context.Pets.AsQueryable();
        var isManager = User.IsInRole("Staff") || User.IsInRole("Admin");

        if (!isManager)
        {
            query = query.Where(p => p.Status != "Adopted");
        }
        else if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(p => p.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(species))
        {
            query = query.Where(p => p.Species.Contains(species));
        }

        if (!string.IsNullOrWhiteSpace(district))
        {
            query = query.Where(p => p.District.Contains(district));
        }

        if (!string.IsNullOrWhiteSpace(gender) && AllowedGenders.Contains(gender))
        {
            query = query.Where(p => p.Gender == gender);
        }

        var pets = await query.OrderByDescending(p => p.CreatedAt).ToListAsync();
        return View(pets);
    }

    // GET: /Pets/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var pet = await _context.Pets.FirstOrDefaultAsync(p => p.PetId == id);
        if (pet == null)
        {
            return NotFound();
        }

        if (User.Identity?.IsAuthenticated == true &&
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            var currentUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserId == userId);
            ViewBag.UserPhone = currentUser?.PhoneNumber;
        }

        return View(pet);
    }

    // GET: /Pets/Create (Staff & Admin)
    [Authorize(Roles = "Staff,Admin")]
    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    // POST: /Pets/Create (Staff & Admin)
    [Authorize(Roles = "Staff,Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        string name,
        string species,
        string gender,
        int ageMonths,
        string district,
        string? description,
        IFormFile? imageFile)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(species) || string.IsNullOrWhiteSpace(district))
        {
            ViewBag.Error = "Vui lòng nhập đầy đủ tên, loài và khu vực.";
            return View();
        }

        string? savedImageUrl = null;

        if (imageFile != null && imageFile.Length > 0)
        {
            var ext = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            if (!allowed.Contains(ext))
            {
                ViewBag.Error = "Chỉ chấp nhận file ảnh (.jpg, .jpeg, .png, .webp).";
                return View();
            }

            var folder = Path.Combine(_env.WebRootPath, "images", "pets");
            Directory.CreateDirectory(folder);

            var fileName = $"{Guid.NewGuid()}{ext}";
            var fullPath = Path.Combine(folder, fileName);

            await using var stream = new FileStream(fullPath, FileMode.Create);
            await imageFile.CopyToAsync(stream);

            savedImageUrl = $"/images/pets/{fileName}";
        }

        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId);

        var pet = new Pet
        {
            Name = name.Trim(),
            Species = species.Trim(),
            Gender = AllowedGenders.Contains(gender) ? gender : "Chưa rõ",
            AgeMonths = Math.Max(0, ageMonths),
            District = district.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            Status = "Available",
            PostedByUserId = userId,
            ImageUrl = savedImageUrl,
            CreatedAt = DateTime.Now
        };

        _context.Pets.Add(pet);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Đã đăng tin thú cưng thành công.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Pets/Edit/5 (Staff & Admin)
    [Authorize(Roles = "Staff,Admin")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var pet = await _context.Pets.FirstOrDefaultAsync(p => p.PetId == id);
        if (pet == null)
        {
            return NotFound();
        }

        return View(pet);
    }

    // POST: /Pets/Edit/5 (Staff & Admin)
    [Authorize(Roles = "Staff,Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        string name,
        string species,
        string gender,
        int ageMonths,
        string district,
        string? description,
        string status,
        IFormFile? imageFile)
    {
        var pet = await _context.Pets.FirstOrDefaultAsync(p => p.PetId == id);
        if (pet == null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(species) || string.IsNullOrWhiteSpace(district))
        {
            ViewBag.Error = "Vui lòng nhập đầy đủ tên, loài và khu vực.";
            return View(pet);
        }

        if (imageFile != null && imageFile.Length > 0)
        {
            var ext = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            if (!allowed.Contains(ext))
            {
                ViewBag.Error = "Chỉ chấp nhận file ảnh (.jpg, .jpeg, .png, .webp).";
                return View(pet);
            }

            var folder = Path.Combine(_env.WebRootPath, "images", "pets");
            Directory.CreateDirectory(folder);

            var fileName = $"{Guid.NewGuid()}{ext}";
            var fullPath = Path.Combine(folder, fileName);

            await using var stream = new FileStream(fullPath, FileMode.Create);
            await imageFile.CopyToAsync(stream);

            pet.ImageUrl = $"/images/pets/{fileName}";
        }

        pet.Name = name.Trim();
        pet.Species = species.Trim();
        pet.Gender = AllowedGenders.Contains(gender) ? gender : "Chưa rõ";
        pet.AgeMonths = Math.Max(0, ageMonths);
        pet.District = district.Trim();
        pet.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (AllowedStatuses.Contains(status))
        {
            pet.Status = status;
        }

        await _context.SaveChangesAsync();

        TempData["Success"] = "Đã cập nhật thông tin thú cưng thành công.";
        return RedirectToAction(nameof(Details), new { id = pet.PetId });
    }

    // POST: /Pets/SubmitRequest
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitRequest(int petId, string? contactPhone, string? note)
    {
        if (User.IsInRole("Staff") || User.IsInRole("Admin"))
        {
            TempData["Error"] = "Tài khoản quản trị/nhân viên không sử dụng chức năng gửi yêu cầu nhận nuôi.";
            return RedirectToAction(nameof(Details), new { id = petId });
        }

        var pet = await _context.Pets.FirstOrDefaultAsync(p => p.PetId == petId);
        if (pet == null)
        {
            return NotFound();
        }

        if (pet.Status == "Adopted")
        {
            TempData["Error"] = "Bé này đã được nhận nuôi rồi.";
            return RedirectToAction(nameof(Details), new { id = petId });
        }

        if (string.IsNullOrWhiteSpace(contactPhone))
        {
            TempData["Error"] = "Vui lòng nhập số điện thoại / Zalo để trạm liên hệ với bạn.";
            return RedirectToAction(nameof(Details), new { id = petId });
        }

        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out var userId))
        {
            return RedirectToAction("Login", "Account");
        }

        bool alreadySent = await _context.AdoptionRequests
            .AnyAsync(r => r.PetId == petId && r.AdopterUserId == userId && r.Status == "Pending");

        if (alreadySent)
        {
            TempData["Error"] = "Bạn đã gửi yêu cầu nhận nuôi bé này và đang chờ duyệt.";
            return RedirectToAction(nameof(Details), new { id = petId });
        }

        var cleanPhone = contactPhone.Trim();

        var request = new AdoptionRequest
        {
            PetId = petId,
            AdopterUserId = userId,
            ContactPhone = cleanPhone,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            Status = "Pending",
            CreatedAt = DateTime.Now
        };

        _context.AdoptionRequests.Add(request);

        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
        if (user != null)
        {
            user.PhoneNumber = cleanPhone;
        }

        if (pet.Status == "Available")
        {
            pet.Status = "Pending";
        }

        await _context.SaveChangesAsync();

        TempData["Success"] = "Gửi yêu cầu nhận nuôi thành công! Trạm sẽ liên hệ qua SĐT/Zalo hoặc phản hồi trên đơn của bạn.";
        return RedirectToAction(nameof(Details), new { id = petId });
    }
}