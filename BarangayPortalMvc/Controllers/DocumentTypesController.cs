using BarangayPortalMvc.Data;
using BarangayPortalMvc.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarangayPortalMvc.Controllers;

public class DocumentTypesController : Controller
{
    private readonly BarangayContext _db;

    public DocumentTypesController(BarangayContext db) => _db = db;

    // GET: DocumentTypes — READ with search (name) and filter (open / off)
    public async Task<IActionResult> Index(string? search, string? status)
    {
        var query = _db.DocumentTypes.Include(d => d.Requests).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(d => d.Name.ToLower().Contains(search.Trim().ToLower()));
        if (status == "open") query = query.Where(d => d.IsActive);
        if (status == "off") query = query.Where(d => !d.IsActive);

        ViewData["Search"] = search;
        ViewData["Status"] = status;
        return View(await query.OrderBy(d => d.Name).ToListAsync());
    }

    // GET: DocumentTypes/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var doc = await _db.DocumentTypes
            .Include(d => d.Requests).ThenInclude(r => r.Resident)
            .FirstOrDefaultAsync(d => d.Id == id);
        return doc == null ? NotFound() : View(doc);
    }

    // GET: DocumentTypes/Create
    public IActionResult Create() => View(new DocumentType());

    // POST: DocumentTypes/Create — CREATE
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,Description,Fee,ProcessingDays,ValidityMonths,Requirements,IsActive")] DocumentType doc)
    {
        await CheckName(doc);
        if (!ModelState.IsValid) return View(doc);

        _db.DocumentTypes.Add(doc);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"{doc.Name} was added.";
        return RedirectToAction(nameof(Index));
    }

    // GET: DocumentTypes/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var doc = await _db.DocumentTypes.FindAsync(id);
        return doc == null ? NotFound() : View(doc);
    }

    // POST: DocumentTypes/Edit/5 — UPDATE
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,Name,Description,Fee,ProcessingDays,ValidityMonths,Requirements,IsActive")] DocumentType input)
    {
        if (id != input.Id) return NotFound();
        await CheckName(input);
        if (!ModelState.IsValid) return View(input);

        var doc = await _db.DocumentTypes.FindAsync(id);
        if (doc == null)
        {
            TempData["Error"] = "This document type was deleted by someone else.";
            return RedirectToAction(nameof(Index));
        }

        doc.Name = input.Name;
        doc.Description = input.Description;
        doc.Fee = decimal.Round(input.Fee, 2);
        doc.ProcessingDays = input.ProcessingDays;
        doc.ValidityMonths = input.ValidityMonths;
        doc.Requirements = input.Requirements;
        doc.IsActive = input.IsActive;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Changes to {doc.Name} were saved.";
        return RedirectToAction(nameof(Index));
    }

    // GET: DocumentTypes/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var doc = await _db.DocumentTypes.Include(d => d.Requests).FirstOrDefaultAsync(d => d.Id == id);
        return doc == null ? NotFound() : View(doc);
    }

    // POST: DocumentTypes/Delete/5 — DELETE (blocked when requests use it; turn it off instead)
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var doc = await _db.DocumentTypes.FindAsync(id);
        if (doc == null) return RedirectToAction(nameof(Index));

        int used = await _db.ClearanceRequests.CountAsync(r => r.DocumentTypeId == id);
        if (used > 0)
        {
            TempData["Error"] = $"{doc.Name} is used by {used} request(s). Edit it and untick \"Open for requests\" instead.";
            return RedirectToAction(nameof(Index));
        }

        _db.DocumentTypes.Remove(doc);
        try
        {
            await _db.SaveChangesAsync();
            TempData["Success"] = $"{doc.Name} was deleted.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = $"{doc.Name} is still linked to other records and can't be deleted.";
        }
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Trims the text fields and rejects a name another document type already uses.</summary>
    private async Task CheckName(DocumentType doc)
    {
        doc.Name = doc.Name?.Trim() ?? "";
        doc.Description = string.IsNullOrWhiteSpace(doc.Description) ? null : doc.Description.Trim();
        doc.Requirements = string.IsNullOrWhiteSpace(doc.Requirements) ? null : string.Join("\n", doc.RequirementList);

        if (doc.Name.Length > 0 && await _db.DocumentTypes.AnyAsync(d => d.Name == doc.Name && d.Id != doc.Id))
            ModelState.AddModelError(nameof(DocumentType.Name), "A document type with this name already exists.");
    }
}
