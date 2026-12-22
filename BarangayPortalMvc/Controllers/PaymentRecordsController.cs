using BarangayPortalMvc.Data;
using BarangayPortalMvc.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarangayPortalMvc.Controllers;

/// <summary>
/// Payments for requests that are "For payment".
/// SIMULATED: no real money moves and nothing connects to GCash or Maya.
/// Staff pick a method and a result (approved or declined); approved payments get an OR number at once.
/// </summary>
public class PaymentRecordsController : Controller
{
    private readonly BarangayContext _db;
    private readonly string _staff;

    public PaymentRecordsController(BarangayContext db, IConfiguration config)
    {
        _db = db;
        _staff = config["Portal:StaffName"] ?? "Barangay staff";
    }

    // GET: PaymentRecords — READ with search (request no., OR no., reference, name) and filters (status, method)
    public async Task<IActionResult> Index(string? search, PaymentStatus? status, PaymentMethod? method)
    {
        var query = _db.PaymentRecords
            .Include(p => p.ClearanceRequest).ThenInclude(r => r!.Resident)
            .Include(p => p.ClearanceRequest).ThenInclude(r => r!.DocumentType)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();   // compared in lower case so the search ignores capitals
            query = query.Where(p => p.ClearanceRequest!.ReferenceNo.ToLower().Contains(s)
                                  || (p.OrNumber != null && p.OrNumber.ToLower().Contains(s))
                                  || (p.ReferenceNo != null && p.ReferenceNo.ToLower().Contains(s))
                                  || p.ClearanceRequest.Resident!.LastName.ToLower().Contains(s)
                                  || p.ClearanceRequest.Resident.FirstName.ToLower().Contains(s));
        }
        if (status is PaymentStatus st) query = query.Where(p => p.Status == st);
        if (method is PaymentMethod m) query = query.Where(p => p.Method == m);

        ViewData["Search"] = search;
        ViewData["Status"] = status;
        ViewData["Method"] = method;
        ViewBag.Declined = await _db.PaymentRecords.CountAsync(p => p.Status == PaymentStatus.Rejected);
        // SQLite has no decimal type, so the amounts are added up here in C#
        ViewBag.Collected = (await _db.PaymentRecords.Where(p => p.Status == PaymentStatus.Paid)
            .Select(p => p.Amount).ToListAsync()).Sum();

        return View(await query.OrderByDescending(p => p.PaidAt).ToListAsync());
    }

    // GET: PaymentRecords/Create?requestId=5
    public async Task<IActionResult> Create(int? requestId)
    {
        if (requestId == null) return NotFound();
        var request = await LoadRequest(requestId.Value);
        if (request == null) return NotFound();

        var problem = CanPay(request);
        if (problem != null)
        {
            TempData["Error"] = problem;
            return RedirectToAction("Details", "ClearanceRequests", new { id = requestId });
        }

        ViewBag.Request = request;
        return View(new PaymentRecord { ClearanceRequestId = request.Id, Amount = request.AmountDue });
    }

    // POST: PaymentRecords/Create — CREATE a simulated payment (approved → Paid + OR; declined → Declined)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("ClearanceRequestId,Method")] PaymentRecord payment, bool declined = false)
    {
        var request = await LoadRequest(payment.ClearanceRequestId);
        if (request == null) return NotFound();

        var problem = CanPay(request);
        if (problem != null)
        {
            TempData["Error"] = problem;
            return RedirectToAction("Details", "ClearanceRequests", new { id = request.Id });
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Request = request;
            payment.Amount = request.AmountDue;
            return View(payment);
        }

        payment.Amount = request.AmountDue;     // always the fee × copies, never typed in
        payment.PaidAt = DateTime.Now;
        payment.VerifiedBy = _staff;
        // GCash/Maya get a made-up 12-digit reference number, like a real e-wallet receipt would have
        payment.ReferenceNo = payment.Method == PaymentMethod.Cash ? null : FakeReferenceNo();

        if (declined)
        {
            payment.Status = PaymentStatus.Rejected;
            request.UpdatedAt = DateTime.Now;       // request stays "For payment" so it can be paid again
            TempData["Error"] = $"Simulated {payment.Method} payment was declined. Nothing was charged; try again.";
        }
        else
        {
            payment.Status = PaymentStatus.Paid;
            payment.OrNumber = await NextOrNumber();
            request.Status = RequestStatus.Processing;
            TempData["Success"] = $"Simulated {payment.Method} payment approved. OR no. {payment.OrNumber} issued.";
        }

        _db.PaymentRecords.Add(payment);
        await _db.SaveChangesAsync();   // payment and request status are saved together
        return RedirectToAction("Details", "ClearanceRequests", new { id = request.Id });
    }

    // GET: PaymentRecords/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var payment = await LoadPayment(id.Value);
        return payment == null ? NotFound() : View(payment);
    }

    // POST: PaymentRecords/Delete/5 — DELETE a declined payment (paid ones are kept)
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var payment = await LoadPayment(id);
        if (payment == null) return RedirectToAction(nameof(Index));
        if (payment.Status is PaymentStatus.Paid or PaymentStatus.Waived)
        {
            TempData["Error"] = "Paid and free payments are kept for the records.";
            return RedirectToAction(nameof(Index));
        }

        _db.PaymentRecords.Remove(payment);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Payment record deleted.";
        return RedirectToAction(nameof(Index));
    }

    // ───────────────────────── Helpers ─────────────────────────

    private static string? CanPay(ClearanceRequest r) =>
        r.Status != RequestStatus.ForPayment ? "This request isn't waiting for payment." : null;

    private static string FakeReferenceNo() =>
        string.Concat(Enumerable.Range(0, 12).Select(i => Random.Shared.Next(i == 0 ? 1 : 0, 10)));

    private Task<ClearanceRequest?> LoadRequest(int id) =>
        _db.ClearanceRequests
            .Include(r => r.Resident)
            .Include(r => r.DocumentType)
            .Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == id);

    private Task<PaymentRecord?> LoadPayment(int id) =>
        _db.PaymentRecords
            .Include(p => p.ClearanceRequest).ThenInclude(r => r!.Resident)
            .Include(p => p.ClearanceRequest).ThenInclude(r => r!.DocumentType)
            .FirstOrDefaultAsync(p => p.Id == id);

    /// <summary>Next official receipt number (starts at 4401).</summary>
    private async Task<string> NextOrNumber()
    {
        var used = await _db.PaymentRecords.Where(p => p.OrNumber != null).Select(p => p.OrNumber!).ToListAsync();
        int last = used.Select(o => int.TryParse(o, out var n) ? n : 0).DefaultIfEmpty(4400).Max();
        return Math.Max(last + 1, 4401).ToString();
    }
}
