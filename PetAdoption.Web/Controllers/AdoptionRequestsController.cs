using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetAdoption.Web.Data;
using PetAdoption.Web.Models;

namespace PetAdoption.Web.Controllers;

[Authorize]
public class AdoptionRequestsController : Controller
{
    private readonly PetAdoptionContext _context;

    public AdoptionRequestsController(PetAdoptionContext context)
    {
        _context = context;
    }

    // GET: /AdoptionRequests
    public async Task<IActionResult> Index()
    {
        var role = User.FindFirstValue(ClaimTypes.Role) ?? "Adopter";
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        int.TryParse(userIdStr, out var userId);

        IQueryable<AdoptionRequest> query = _context.AdoptionRequests;

        if (role == "Adopter")
        {
            query = query.Where(r => r.AdopterUserId == userId);
        }

        var requests = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();

        ViewBag.Pets = await _context.Pets.ToDictionaryAsync(p => p.PetId);
        ViewBag.Users = await _context.Users.ToDictionaryAsync(u => u.UserId);
        ViewBag.Role = role;

        return View(requests);
    }

    // POST: /AdoptionRequests/Approve/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Staff,Admin")]
    public async Task<IActionResult> Approve(int id, string? staffReply)
    {
        var request = await _context.AdoptionRequests.FirstOrDefaultAsync(r => r.RequestId == id);
        if (request == null) return NotFound();

        request.Status = "Approved";
        request.StaffReply = string.IsNullOrWhiteSpace(staffReply)
            ? "Đơn của bạn đã được duyệt! Vui lòng giữ liên lạc qua SĐT/Zalo để trạm hẹn lịch đón bé."
            : staffReply.Trim();

        var pet = await _context.Pets.FirstOrDefaultAsync(p => p.PetId == request.PetId);
        if (pet != null)
        {
            pet.Status = "Adopted";

            var otherPending = await _context.AdoptionRequests
                .Where(r => r.PetId == pet.PetId && r.RequestId != request.RequestId && r.Status == "Pending")
                .ToListAsync();

            foreach (var item in otherPending)
            {
                item.Status = "Rejected";
                if (string.IsNullOrWhiteSpace(item.StaffReply))
                {
                    item.StaffReply = "Bé đã tìm được gia đình phù hợp trước đó. Cảm ơn bạn đã quan tâm!";
                }
            }
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã duyệt đơn nhận nuôi và gửi phản hồi cho người đăng ký.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /AdoptionRequests/Reject/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Staff,Admin")]
    public async Task<IActionResult> Reject(int id, string? staffReply)
    {
        var request = await _context.AdoptionRequests.FirstOrDefaultAsync(r => r.RequestId == id);
        if (request == null) return NotFound();

        request.Status = "Rejected";
        request.StaffReply = string.IsNullOrWhiteSpace(staffReply)
            ? "Rất tiếc, điều kiện hiện tại chưa phù hợp với bé. Bạn có thể tham khảo các bé khác tại trạm nhé."
            : staffReply.Trim();

        var pet = await _context.Pets.FirstOrDefaultAsync(p => p.PetId == request.PetId);
        if (pet != null && pet.Status != "Adopted")
        {
            bool hasOtherPending = await _context.AdoptionRequests
                .AnyAsync(r => r.PetId == pet.PetId && r.RequestId != request.RequestId && r.Status == "Pending");

            pet.Status = hasOtherPending ? "Pending" : "Available";
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã từ chối đơn nhận nuôi và gửi phản hồi.";
        return RedirectToAction(nameof(Index));
    }
}