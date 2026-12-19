using BarangayPortalMvc.Data;
using BarangayPortalMvc.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarangayPortalMvc.Controllers;

public class ResidentsController : Controller
{
    private readonly BarangayContext _db;

    public ResidentsController(BarangayContext db) => _db = db;

    public static readonly string[] Puroks = { "Purok 1", "Purok 2", "Purok 3", "Purok 4", "Purok 5", "Purok 6", "Purok 7" };

    // GET: Residents — READ with server-side search (name, street) and filter (purok)
    public async Task<IActionResult> Index(string? search, string? purok)
    {
        var query = _db.Residents.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();   // compared in lower case so the search ignores capitals
            query = query.Where(r => r.FirstName.ToLower().Contains(s) || r.LastName.ToLower().Contains(s)
                                  || (r.MiddleName != null && r.MiddleName.ToLower().Contains(s)) || r.Address.ToLower().Contains(s));
        }
        if (!string.IsNullOrWhiteSpace(purok))
            query = query.Where(r => r.Purok == purok);

        ViewData["Search"] = search;
        ViewData["Purok"] = purok;
        ViewData["Total"] = await _db.Residents.CountAsync();

        var residents = await query.OrderBy(r => r.LastName).ThenBy(r => r.FirstName).ToListAsync();
        return View(residents);
    }

    // GET: Residents/Details/5 — the resident and every request they filed
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var resident = await _db.Residents
            .Include(r => r.Requests).ThenInclude(q => q.DocumentType)
            .FirstOrDefaultAsync(r => r.Id == id);

        return resident == null ? NotFound() : View(resident);
    }

    // GET: Residents/Create
    public IActionResult Create() => View(new Resident());

    // POST: Residents/Create — CREATE
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("FirstName,MiddleName,LastName,BirthDate,Sex,CivilStatus,Address,Purok,ContactNumber,ResidentSinceYear,IsVoter")] Resident resident)
    {
        Clean(resident);
        if (!ModelState.IsValid) return View(resident);

        resident.CreatedAt = DateTime.Now;
        _db.Residents.Add(resident);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"{resident.FullName} was added.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Residents/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var resident = await _db.Residents.FindAsync(id);
        return resident == null ? NotFound() : View(resident);
    }

    // POST: Residents/Edit/5 — UPDATE
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,FirstName,MiddleName,LastName,BirthDate,Sex,CivilStatus,Address,Purok,ContactNumber,ResidentSinceYear,IsVoter")] Resident input)
    {
        if (id != input.Id) return NotFound();
        Clean(input);
        if (!ModelState.IsValid) return View(input);

        var resident = await _db.Residents.FindAsync(id);
        if (resident == null)
        {
            TempData["Error"] = "This resident was deleted by someone else.";
            return RedirectToAction(nameof(Index));
        }

        resident.FirstName = input.FirstName;
        resident.MiddleName = input.MiddleName;
        resident.LastName = input.LastName;
        resident.BirthDate = input.BirthDate;
        resident.Sex = input.Sex;
        resident.CivilStatus = input.CivilStatus;
        resident.Address = input.Address;
        resident.Purok = input.Purok;
        resident.ContactNumber = input.ContactNumber;
        resident.ResidentSinceYear = input.ResidentSinceYear;
        resident.IsVoter = input.IsVoter;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Changes to {resident.FullName} were saved.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Residents/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var resident = await _db.Residents.Include(r => r.Requests).FirstOrDefaultAsync(r => r.Id == id);
        return resident == null ? NotFound() : View(resident);
    }

    // POST: Residents/Delete/5 — DELETE (blocked when the resident has requests on file)
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var resident = await _db.Residents.FindAsync(id);
        if (resident == null) return RedirectToAction(nameof(Index));

        int requests = await _db.ClearanceRequests.CountAsync(r => r.ResidentId == id);
        if (requests > 0)
        {
            TempData["Error"] = $"{resident.FullName} has {requests} request(s) on file and can't be deleted.";
            return RedirectToAction(nameof(Index));
        }

        _db.Residents.Remove(resident);
        try
        {
            await _db.SaveChangesAsync();
            TempData["Success"] = $"{resident.FullName} was deleted.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = $"{resident.FullName} is still linked to other records and can't be deleted.";
        }
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Trims the text fields; an empty middle name or contact number is saved as NULL.</summary>
    private void Clean(Resident r)
    {
        r.FirstName = r.FirstName?.Trim() ?? "";
        r.MiddleName = string.IsNullOrWhiteSpace(r.MiddleName) ? null : r.MiddleName.Trim();
        r.LastName = r.LastName?.Trim() ?? "";
        r.Address = r.Address?.Trim() ?? "";
        r.ContactNumber = string.IsNullOrWhiteSpace(r.ContactNumber) ? null : r.ContactNumber.Trim();
    }
}
