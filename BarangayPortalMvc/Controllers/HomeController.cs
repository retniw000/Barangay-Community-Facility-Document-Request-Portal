using System.Diagnostics;
using BarangayPortalMvc.Data;
using BarangayPortalMvc.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarangayPortalMvc.Controllers;

public class HomeController : Controller
{
    private readonly BarangayContext _db;

    public HomeController(BarangayContext db) => _db = db;

    // GET: / — dashboard with counts and the latest requests
    public async Task<IActionResult> Index()
    {
        var open = new[] { RequestStatus.Submitted, RequestStatus.UnderReview, RequestStatus.ForPayment,
                           RequestStatus.Processing, RequestStatus.ReadyForPickup };

        ViewBag.Residents = await _db.Residents.CountAsync();
        ViewBag.Documents = await _db.DocumentTypes.CountAsync(d => d.IsActive);
        ViewBag.OpenRequests = await _db.ClearanceRequests.CountAsync(r => open.Contains(r.Status));
        ViewBag.ForPayment = await _db.ClearanceRequests.CountAsync(r => r.Status == RequestStatus.ForPayment);
        ViewBag.ReadyForPickup = await _db.ClearanceRequests.CountAsync(r => r.Status == RequestStatus.ReadyForPickup);
        // SQLite has no decimal type, so the amounts are added up here in C#
        ViewBag.Collected = (await _db.PaymentRecords
            .Where(p => p.Status == PaymentStatus.Paid)
            .Select(p => p.Amount).ToListAsync()).Sum();

        var latest = await _db.ClearanceRequests
            .Include(r => r.Resident)
            .Include(r => r.DocumentType)
            .OrderByDescending(r => r.UpdatedAt)
            .Take(8)
            .ToListAsync();

        return View(latest);
    }

    // GET: /Home/Stamp — changes whenever any table changes; pages check it every few seconds (live refresh)
    [HttpGet]
    public async Task<IActionResult> Stamp()
    {
        var parts = new object?[]
        {
            await _db.Residents.CountAsync(),
            await _db.Residents.MaxAsync(r => (DateTime?)r.UpdatedAt),
            await _db.DocumentTypes.CountAsync(),
            await _db.DocumentTypes.MaxAsync(d => (DateTime?)d.UpdatedAt),
            await _db.ClearanceRequests.CountAsync(),
            await _db.ClearanceRequests.MaxAsync(r => (DateTime?)r.UpdatedAt),
            await _db.PaymentRecords.CountAsync(),
            await _db.PaymentRecords.SumAsync(p => (int)p.Status)
        };
        return Json(new { stamp = string.Join("|", parts.Select(p => p is DateTime d ? d.Ticks.ToString() : p?.ToString() ?? "-")) });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
