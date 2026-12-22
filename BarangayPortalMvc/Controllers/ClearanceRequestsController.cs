using BarangayPortalMvc.Data;
using BarangayPortalMvc.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BarangayPortalMvc.Controllers;

/// <summary>
/// Document requests and their workflow:
/// Submitted → Under review → For payment → Processing → Ready for pickup → Released (or Rejected / Cancelled).
/// </summary>
public class ClearanceRequestsController : Controller
{
    private readonly BarangayContext _db;
    private readonly string _staff;

    public ClearanceRequestsController(BarangayContext db, IConfiguration config)
    {
        _db = db;
        _staff = config["Portal:StaffName"] ?? "Barangay staff";
    }

    public static readonly string[] Purposes =
        { "Employment", "Scholarship", "Bank loan", "Business", "Travel", "School requirement", "Medical assistance", "Other" };

    private static readonly RequestStatus[] Closed = { RequestStatus.Released, RequestStatus.Rejected, RequestStatus.Cancelled };

    // GET: ClearanceRequests — READ with search (name, request no.) and filters (status, document)
    public async Task<IActionResult> Index(string? search, string? status, int? documentTypeId)
    {
        var query = _db.ClearanceRequests
            .Include(r => r.Resident)
            .Include(r => r.DocumentType)
            .Include(r => r.Payments)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();   // compared in lower case so the search ignores capitals
            query = query.Where(r => r.ReferenceNo.ToLower().Contains(s)
                                  || r.Resident!.FirstName.ToLower().Contains(s) || r.Resident.LastName.ToLower().Contains(s));
        }

        // status: empty = open requests, "all" = everything, or one status name
        status = string.IsNullOrEmpty(status) ? "open" : status;
        if (status == "open")
            query = query.Where(r => !Closed.Contains(r.Status));
        else if (Enum.TryParse<RequestStatus>(status, out var exact))
            query = query.Where(r => r.Status == exact);

        if (documentTypeId is int docId)
            query = query.Where(r => r.DocumentTypeId == docId);

        // Counts for the cards at the top
        var counts = await _db.ClearanceRequests
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();
        ViewBag.Counts = counts.ToDictionary(c => c.Status, c => c.Count);

        ViewData["Search"] = search;
        ViewData["Status"] = status;
        ViewData["DocumentTypeId"] = documentTypeId;
        ViewBag.DocumentTypes = new SelectList(await _db.DocumentTypes.OrderBy(d => d.Name).ToListAsync(), "Id", "Name", documentTypeId);

        var requests = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();
        return View(requests);
    }

    // GET: ClearanceRequests/Details/5 — the request, its payments, and the next actions
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var request = await Load(id.Value);
        return request == null ? NotFound() : View(request);
    }

    // GET: ClearanceRequests/Create
    public async Task<IActionResult> Create(int? residentId, int? documentTypeId)
    {
        await FillLists(residentId, documentTypeId);
        return View(new ClearanceRequest { ResidentId = residentId ?? 0, DocumentTypeId = documentTypeId ?? 0 });
    }

    // POST: ClearanceRequests/Create — CREATE a request (walk-in or on behalf of a resident)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("ResidentId,DocumentTypeId,Purpose,Copies")] ClearanceRequest request)
    {
        var resident = await _db.Residents.FindAsync(request.ResidentId);
        var doc = await _db.DocumentTypes.FindAsync(request.DocumentTypeId);

        if (resident == null) ModelState.AddModelError(nameof(request.ResidentId), "Choose a resident.");
        if (doc == null) ModelState.AddModelError(nameof(request.DocumentTypeId), "Choose a document.");
        else if (!doc.IsActive) ModelState.AddModelError(nameof(request.DocumentTypeId), $"{doc.Name} isn't open for requests right now.");

        // Rule: one open request per resident per document
        if (resident != null && doc != null && await _db.ClearanceRequests.AnyAsync(r =>
                r.ResidentId == resident.Id && r.DocumentTypeId == doc.Id && !Closed.Contains(r.Status)))
            ModelState.AddModelError("", $"{resident.FirstName} already has an open {doc.Name} request.");

        if (!ModelState.IsValid)
        {
            await FillLists(request.ResidentId, request.DocumentTypeId);
            return View(request);
        }

        request.ReferenceNo = await NextReferenceNo();
        request.Status = RequestStatus.Submitted;
        request.CreatedAt = DateTime.Now;
        _db.ClearanceRequests.Add(request);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Request {request.ReferenceNo} was filed.";
        return RedirectToAction(nameof(Details), new { id = request.Id });
    }

    // GET: ClearanceRequests/Edit/5 — only purpose and copies, before approval
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var request = await Load(id.Value);
        if (request == null) return NotFound();
        if (!CanEdit(request))
        {
            TempData["Error"] = "Only requests that haven't been approved yet can be edited.";
            return RedirectToAction(nameof(Details), new { id });
        }
        ViewBag.Purposes = new SelectList(Purposes, request.Purpose);
        return View(request);
    }

    // POST: ClearanceRequests/Edit/5 — UPDATE purpose and copies
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Purpose,Copies")] ClearanceRequest input)
    {
        if (id != input.Id) return NotFound();
        var request = await Load(id);
        if (request == null) return NotFound();
        if (!CanEdit(request))
        {
            TempData["Error"] = "This request was approved or closed in the meantime, so it can't be edited.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Only Purpose and Copies come from the form; ignore errors on fields it doesn't send
        foreach (var key in ModelState.Keys.Where(k => k is not (nameof(input.Purpose) or nameof(input.Copies))).ToList())
            ModelState.Remove(key);
        if (!ModelState.IsValid)
        {
            request.Purpose = input.Purpose;
            request.Copies = input.Copies;
            ViewBag.Purposes = new SelectList(Purposes, input.Purpose);
            return View(request);
        }

        request.Purpose = input.Purpose.Trim();
        request.Copies = input.Copies;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Request {request.ReferenceNo} was updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: ClearanceRequests/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var request = await Load(id.Value);
        return request == null ? NotFound() : View(request);
    }

    // POST: ClearanceRequests/Delete/5 — DELETE (only new, rejected or cancelled requests with nothing paid)
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var request = await Load(id);
        if (request == null) return RedirectToAction(nameof(Index));
        if (!CanDelete(request))
        {
            TempData["Error"] = $"Request {request.ReferenceNo} has a payment or is in progress, so it's kept for the records.";
            return RedirectToAction(nameof(Details), new { id });
        }

        _db.ClearanceRequests.Remove(request);   // its payment records are deleted with it (cascade)
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Request {request.ReferenceNo} was deleted.";
        return RedirectToAction(nameof(Index));
    }

    // ───────────────────────── Workflow (UPDATE status) ─────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Review(int id) =>
        Step(id, "moved to review", new[] { RequestStatus.Submitted }, r => r.Status = RequestStatus.UnderReview);

    /// <summary>Approve. Free documents (fee × copies = 0) get a waived payment and skip to processing.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Approve(int id) =>
        Step(id, "approved", new[] { RequestStatus.Submitted, RequestStatus.UnderReview }, r =>
        {
            if (r.AmountDue == 0)
            {
                r.Payments.Add(new PaymentRecord
                {
                    Amount = 0, Method = PaymentMethod.Cash, Status = PaymentStatus.Waived,
                    PaidAt = DateTime.Now, VerifiedBy = _staff
                });
                r.Status = RequestStatus.Processing;
            }
            else r.Status = RequestStatus.ForPayment;
        });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["Error"] = "Give a reason so the resident knows what to fix.";
            return RedirectToAction(nameof(Details), new { id });
        }
        return await Step(id, "rejected", new[] { RequestStatus.Submitted, RequestStatus.UnderReview }, r =>
        {
            r.Status = RequestStatus.Rejected;
            r.Remarks = reason.Trim().Length > 255 ? reason.Trim()[..255] : reason.Trim();
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var request = await Load(id);
        if (request?.HasPendingPayment == true)
        {
            TempData["Error"] = "A payment is still being checked. Confirm or reject it first.";
            return RedirectToAction(nameof(Details), new { id });
        }
        return await Step(id, "cancelled",
            new[] { RequestStatus.Submitted, RequestStatus.UnderReview, RequestStatus.ForPayment }, r =>
            {
                r.Status = RequestStatus.Cancelled;
                r.Remarks = "Cancelled at the resident's request";
            });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> MarkReady(int id) =>
        Step(id, "marked ready for pickup", new[] { RequestStatus.Processing }, r => r.Status = RequestStatus.ReadyForPickup);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Release(int id) =>
        Step(id, "released", new[] { RequestStatus.ReadyForPickup }, r =>
        {
            r.Status = RequestStatus.Released;
            r.ReleasedAt = DateTime.Now;
            r.Remarks = $"Released by {_staff}";
        });

    // ───────────────────────── Helpers ─────────────────────────

    /// <summary>Runs one workflow step if the request is in an allowed status, then saves.</summary>
    private async Task<IActionResult> Step(int id, string done, RequestStatus[] allowed, Action<ClearanceRequest> change)
    {
        var request = await Load(id);
        if (request == null) return NotFound();

        if (!allowed.Contains(request.Status))
        {
            TempData["Error"] = $"Not allowed while the request is {Label(request.Status).ToLowerInvariant()}.";
            return RedirectToAction(nameof(Details), new { id });
        }

        change(request);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Request {request.ReferenceNo} was {done}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private Task<ClearanceRequest?> Load(int id) =>
        _db.ClearanceRequests
            .Include(r => r.Resident)
            .Include(r => r.DocumentType)
            .Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == id);

    public static bool CanEdit(ClearanceRequest r) =>
        r.Status is RequestStatus.Submitted or RequestStatus.UnderReview;

    public static bool CanDelete(ClearanceRequest r) =>
        r.Status is RequestStatus.Submitted or RequestStatus.Rejected or RequestStatus.Cancelled
        && !r.Payments.Any(p => p.Status == PaymentStatus.Paid);

    public static string Label(RequestStatus s) => s switch
    {
        RequestStatus.UnderReview => "Under review",
        RequestStatus.ForPayment => "For payment",
        RequestStatus.ReadyForPickup => "Ready for pickup",
        _ => s.ToString()
    };

    /// <summary>Next reference number for this year, e.g. 2026-0001.</summary>
    private async Task<string> NextReferenceNo()
    {
        string prefix = $"{DateTime.Now.Year}-";
        var used = await _db.ClearanceRequests
            .Where(r => r.ReferenceNo.StartsWith(prefix))
            .Select(r => r.ReferenceNo)
            .ToListAsync();
        int last = used.Select(r => int.TryParse(r[prefix.Length..], out var n) ? n : 0).DefaultIfEmpty(0).Max();
        return $"{prefix}{last + 1:0000}";
    }

    private async Task FillLists(int? residentId, int? documentTypeId)
    {
        var residents = await _db.Residents.OrderBy(r => r.LastName).ThenBy(r => r.FirstName).ToListAsync();
        ViewBag.Residents = new SelectList(
            residents.Select(r => new { r.Id, Name = $"{r.LastName}, {r.FirstName} · {r.Purok}" }), "Id", "Name", residentId);

        var docs = await _db.DocumentTypes.Where(d => d.IsActive).OrderBy(d => d.Name).ToListAsync();
        ViewBag.DocumentTypes = new SelectList(
            docs.Select(d => new { d.Id, Name = d.Fee == 0 ? $"{d.Name} · Free" : $"{d.Name} · ₱{d.Fee:N2}" }), "Id", "Name", documentTypeId);
        ViewBag.Fees = docs.ToDictionary(d => d.Id, d => d.Fee);
        ViewBag.Purposes = new SelectList(Purposes);
    }
}
