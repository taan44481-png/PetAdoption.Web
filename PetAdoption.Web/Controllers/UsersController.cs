using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetAdoption.Web.Data;
using PetAdoption.Web.Models;

namespace PetAdoption.Web.Controllers;

[Authorize(Roles = "Admin")]
public class UsersController : Controller
{
    private readonly PetAdoptionContext _context;
    private readonly PasswordHasher<User> _hasher = new();

    public UsersController(PetAdoptionContext context)
    {
        _context = context;
    }

    // GET: /Users (Danh sách tài khoản + tìm kiếm Email & lọc Vai trò)
    public async Task<IActionResult> Index(string? email, string? role)
    {
        var query = _context.Users.AsQueryable();

        if (!string.IsNullOrWhiteSpace(email))
        {
            var keyword = email.Trim().ToLowerInvariant();
            query = query.Where(u => u.Email.ToLower().Contains(keyword));
        }

        if (!string.IsNullOrWhiteSpace(role))
        {
            var allowedRoles = new[] { "Adopter", "Staff", "Admin" };
            if (allowedRoles.Contains(role))
            {
                query = query.Where(u => u.Role == role);
            }
        }

        ViewBag.SearchEmail = email?.Trim();
        ViewBag.SelectedRole = role;

        var users = await query
            .OrderByDescending(u => u.CreatedAt)
            .ToListAsync();
        return View(users);
    }

    // GET: /Users/Create (Thêm tài khoản mới)
    [HttpGet]
    public IActionResult Create() => View();

    // POST: /Users/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string fullName, string email, string password, string role = "Staff")
    {
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            ViewBag.Error = "Vui lòng nhập đầy đủ họ tên, email và mật khẩu.";
            return View();
        }

        email = email.Trim().ToLowerInvariant();
        if (await _context.Users.AnyAsync(u => u.Email == email))
        {
            ViewBag.Error = "Email này đã tồn tại trong hệ thống.";
            return View();
        }

        var allowedRoles = new[] { "Adopter", "Staff", "Admin" };
        var assignedRole = allowedRoles.Contains(role) ? role : "Staff";

        var user = new User
        {
            FullName = fullName.Trim(),
            Email = email,
            Role = assignedRole,
            IsActive = true,
            CreatedAt = DateTime.Now
        };
        user.PasswordHash = _hasher.HashPassword(user, password);

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Đã tạo tài khoản {assignedRole} cho {user.Email}.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Users/Edit/5 (Sửa thông tin tài khoản)
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == id);
        if (user == null) return NotFound();

        return View(user);
    }

    // POST: /Users/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int userId, string fullName, string email, string role, string? newPassword)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
        if (user == null) return NotFound();

        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email))
        {
            ViewBag.Error = "Họ tên và Email không được để trống.";
            return View(user);
        }

        email = email.Trim().ToLowerInvariant();
        if (await _context.Users.AnyAsync(u => u.Email == email && u.UserId != userId))
        {
            ViewBag.Error = "Email này đã được sử dụng bởi tài khoản khác.";
            return View(user);
        }

        var allowedRoles = new[] { "Adopter", "Staff", "Admin" };
        if (!allowedRoles.Contains(role))
        {
            ViewBag.Error = "Vai trò không hợp lệ.";
            return View(user);
        }

        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentUserId);
        if (user.UserId == currentUserId && role != "Admin")
        {
            ViewBag.Error = "Không thể tự hạ quyền của tài khoản Admin đang đăng nhập.";
            return View(user);
        }

        if (user.Role == "Admin" && role != "Admin")
        {
            var adminCount = await _context.Users.CountAsync(u => u.Role == "Admin");
            if (adminCount <= 1)
            {
                ViewBag.Error = "Hệ thống phải có ít nhất một tài khoản Admin.";
                return View(user);
            }
        }

        user.FullName = fullName.Trim();
        user.Email = email;
        user.Role = role;

        if (!string.IsNullOrWhiteSpace(newPassword))
        {
            if (newPassword.Length < 6)
            {
                ViewBag.Error = "Mật khẩu mới phải có ít nhất 6 ký tự.";
                return View(user);
            }
            user.PasswordHash = _hasher.HashPassword(user, newPassword);
        }

        await _context.SaveChangesAsync();

        TempData["Success"] = $"Đã cập nhật thông tin tài khoản {user.Email}.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Users/ToggleStatus (Khóa / Mở khóa tài khoản)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(int userId)
    {
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentUserId);
        if (userId == currentUserId)
        {
            TempData["Error"] = "Không thể tự khóa tài khoản Admin đang đăng nhập.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
        if (user == null) return NotFound();

        if (user.IsActive && user.Role == "Admin")
        {
            var activeAdminCount = await _context.Users.CountAsync(u => u.Role == "Admin" && u.IsActive);
            if (activeAdminCount <= 1)
            {
                TempData["Error"] = "Hệ thống phải có ít nhất một tài khoản Admin đang hoạt động.";
                return RedirectToAction(nameof(Index));
            }
        }

        user.IsActive = !user.IsActive;
        await _context.SaveChangesAsync();

        TempData["Success"] = user.IsActive
            ? $"Đã mở khóa tài khoản {user.Email}."
            : $"Đã khóa tài khoản {user.Email}.";

        return RedirectToAction(nameof(Index));
    }

    // POST: /Users/Delete
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int userId)
    {
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentUserId);
        if (userId == currentUserId)
        {
            TempData["Error"] = "Không thể tự xóa tài khoản Admin đang đăng nhập.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
        if (user == null) return NotFound();

        if (user.Role == "Admin")
        {
            var adminCount = await _context.Users.CountAsync(u => u.Role == "Admin");
            if (adminCount <= 1)
            {
                TempData["Error"] = "Không thể xóa tài khoản Admin cuối cùng của hệ thống.";
                return RedirectToAction(nameof(Index));
            }
        }

        try
        {
            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Đã xóa tài khoản {user.Email}.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = $"Không thể xóa tài khoản {user.Email} vì đang có đơn nhận nuôi hoặc dữ liệu liên kết.";
        }

        return RedirectToAction(nameof(Index));
    }
}