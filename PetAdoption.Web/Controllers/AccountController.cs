using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetAdoption.Web.Data;
using PetAdoption.Web.Models;

namespace PetAdoption.Web.Controllers;

public class AccountController : Controller
{
    private readonly PetAdoptionContext _context;
    private readonly PasswordHasher<User> _hasher = new();

    public AccountController(PetAdoptionContext context)
    {
        _context = context;
    }

    // GET: /Account/Register
    [HttpGet]
    public IActionResult Register() => View();

    // POST: /Account/Register
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(string fullName, string email, string password, string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            ViewBag.Error = "Vui lòng nhập đầy đủ họ tên, email và mật khẩu.";
            return View();
        }

        email = email.Trim().ToLowerInvariant();
        if (await _context.Users.AnyAsync(u => u.Email == email))
        {
            ViewBag.Error = "Email này đã được đăng ký.";
            return View();
        }

        var user = new User
        {
            FullName = fullName.Trim(),
            Email = email,
            PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim(),
            Role = "Adopter",
            IsActive = true,
            CreatedAt = DateTime.Now
        };
        user.PasswordHash = _hasher.HashPassword(user, password);

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        await SignInUserAsync(user);
        return RedirectToAction("Index", "Home");
    }

    // GET: /Account/Login
    [HttpGet]
    public IActionResult Login() => View();

    // POST: /Account/Login
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            ViewBag.Error = "Vui lòng nhập email và mật khẩu.";
            return View();
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail);
        if (user == null)
        {
            ViewBag.Error = "Sai email hoặc mật khẩu.";
            return View();
        }

        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed)
        {
            ViewBag.Error = "Sai email hoặc mật khẩu.";
            return View();
        }

        if (!user.IsActive)
        {
            ViewBag.Error = "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ quản trị viên.";
            return View();
        }

        await SignInUserAsync(user);
        return RedirectToAction("Index", "Home");
    }

    // GET: /Account/Profile
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out var userId))
        {
            return RedirectToAction(nameof(Login));
        }

        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserId == userId);
        if (user == null || !user.IsActive)
        {
            return RedirectToAction(nameof(Logout));
        }

        return View(user);
    }

    // POST: /Account/Profile
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(
        string fullName,
        string email,
        string? phoneNumber,
        string? currentPassword,
        string? newPassword,
        string? confirmPassword)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out var userId))
        {
            return RedirectToAction(nameof(Login));
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
        if (user == null || !user.IsActive)
        {
            return RedirectToAction(nameof(Logout));
        }

        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email))
        {
            ViewBag.Error = "Họ tên và Email không được để trống.";
            return View(user);
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();
        bool emailExists = await _context.Users
            .AnyAsync(u => u.UserId != userId && u.Email.ToLower() == normalizedEmail);

        if (emailExists)
        {
            ViewBag.Error = "Email này đã được sử dụng bởi tài khoản khác.";
            return View(user);
        }

        bool wantsPasswordChange = !string.IsNullOrWhiteSpace(currentPassword) ||
                                   !string.IsNullOrWhiteSpace(newPassword) ||
                                   !string.IsNullOrWhiteSpace(confirmPassword);

        if (wantsPasswordChange)
        {
            if (string.IsNullOrWhiteSpace(currentPassword) ||
                string.IsNullOrWhiteSpace(newPassword) ||
                string.IsNullOrWhiteSpace(confirmPassword))
            {
                ViewBag.Error = "Nếu muốn đổi mật khẩu, vui lòng nhập đủ mật khẩu hiện tại, mật khẩu mới và xác nhận mật khẩu.";
                return View(user);
            }

            if (newPassword.Length < 6)
            {
                ViewBag.Error = "Mật khẩu mới phải có ít nhất 6 ký tự.";
                return View(user);
            }

            if (newPassword != confirmPassword)
            {
                ViewBag.Error = "Xác nhận mật khẩu mới không khớp.";
                return View(user);
            }

            var verifyResult = _hasher.VerifyHashedPassword(user, user.PasswordHash, currentPassword);
            if (verifyResult == PasswordVerificationResult.Failed)
            {
                ViewBag.Error = "Mật khẩu hiện tại không chính xác.";
                return View(user);
            }

            user.PasswordHash = _hasher.HashPassword(user, newPassword);
        }

        user.FullName = fullName.Trim();
        user.Email = normalizedEmail;
        user.PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();

        await _context.SaveChangesAsync();
        await SignInUserAsync(user);

        ViewBag.Success = "Đã cập nhật thông tin cá nhân thành công!";
        return View(user);
    }

    // POST: /Account/Logout
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync("CookieAuth");
        return RedirectToAction("Index", "Home");
    }

    // GET: /Account/AccessDenied
    [HttpGet]
    public IActionResult AccessDenied(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    private async Task SignInUserAsync(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role)
        };

        var identity = new ClaimsIdentity(claims, "CookieAuth");
        await HttpContext.SignInAsync("CookieAuth", new ClaimsPrincipal(identity));
    }
}