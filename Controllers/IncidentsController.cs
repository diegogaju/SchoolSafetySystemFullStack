using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text;
using SchoolSafetyManagementSystem.Data;
using SchoolSafetyManagementSystem.Models;
using SchoolSafetyManagementSystem.ViewModels;

namespace SchoolSafetyManagementSystem.Controllers;

[Authorize]
public class IncidentsController : Controller
{
    private readonly ApplicationDbContext _context;

    public IncidentsController(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Displays a filterable, searchable list of all incidents ordered by date descending.
    /// </summary>
    public async Task<IActionResult> Index(string? searchTerm, IncidentStatus? status, int? categoryId)
    {
        var query = _context.Incidents
            .Include(incident => incident.Category)
            .Include(incident => incident.LocationReference)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(incident =>
                incident.IncidentReference.Contains(searchTerm) ||
                incident.Title.Contains(searchTerm) ||
                incident.Location.Contains(searchTerm) ||
                (incident.LocationReference != null && incident.LocationReference.Name.Contains(searchTerm)));
        }

        if (status.HasValue)
        {
            query = query.Where(incident => incident.Status == status.Value);
        }

        if (categoryId.HasValue)
        {
            query = query.Where(incident => incident.CategoryId == categoryId.Value);
        }

        ViewBag.SearchTerm = searchTerm;
        ViewBag.Status = status;
        ViewBag.CategoryId = categoryId;
        ViewBag.Statuses = new SelectList(Enum.GetValues<IncidentStatus>());
        ViewBag.Categories = new SelectList(
            await _context.IncidentCategories.AsNoTracking().OrderBy(category => category.Name).ToListAsync(),
            nameof(IncidentCategory.CategoryId),
            nameof(IncidentCategory.Name));

        return View(await query.OrderByDescending(incident => incident.IncidentDate).ToListAsync());
    }

    /// <summary>
    /// Exports the current filtered incident list as a downloadable CSV file.
    /// </summary>
    public async Task<IActionResult> ExportCsv(string? searchTerm, IncidentStatus? status, int? categoryId)
    {
        var query = _context.Incidents
            .Include(incident => incident.Category)
            .Include(incident => incident.LocationReference)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(incident =>
                incident.IncidentReference.Contains(searchTerm) ||
                incident.Title.Contains(searchTerm) ||
                incident.Location.Contains(searchTerm) ||
                (incident.LocationReference != null && incident.LocationReference.Name.Contains(searchTerm)));
        }

        if (status.HasValue)
        {
            query = query.Where(incident => incident.Status == status.Value);
        }

        if (categoryId.HasValue)
        {
            query = query.Where(incident => incident.CategoryId == categoryId.Value);
        }

        var incidents = await query.OrderByDescending(incident => incident.IncidentDate).ToListAsync();
        var csv = new StringBuilder();
        csv.AppendLine("Reference,Title,Category,Location,Incident Date,Status,Severity,Reporter,Reporter Contact,Resolution Notes");

        foreach (var incident in incidents)
        {
            csv.AppendLine(string.Join(',',
                CsvEscape(incident.IncidentReference),
                CsvEscape(incident.Title),
                CsvEscape(incident.Category?.Name),
                CsvEscape(incident.LocationReference?.Name ?? incident.Location),
                CsvEscape(incident.IncidentDate.ToString("yyyy-MM-dd HH:mm")),
                CsvEscape(incident.Status.ToString()),
                CsvEscape(incident.Severity.ToString()),
                CsvEscape(incident.ReporterName),
                CsvEscape(incident.ReporterContact),
                CsvEscape(incident.ResolutionNotes)));
        }

        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", $"school-safety-incidents-{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }

    /// <summary>
    /// Returns a print-friendly view of a single incident by its ID.
    /// </summary>
    public async Task<IActionResult> Print(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var incident = await _context.Incidents
            .Include(item => item.Category)
            .Include(item => item.LocationReference)
            .Include(item => item.Details)
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.IncidentId == id);

        return incident is null ? NotFound() : View(incident);
    }

    /// <summary>
    /// Displays the full details of a single incident including category, location, and detail records.
    /// </summary>
    public async Task<IActionResult> Details(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var incident = await _context.Incidents
            .Include(item => item.Category)
            .Include(item => item.LocationReference)
            .Include(item => item.Details)
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.IncidentId == id);

        return incident is null ? NotFound() : View(incident);
    }

    /// <summary>
    /// Renders the incident creation form with populated dropdowns.
    /// </summary>
    public async Task<IActionResult> Create()
    {
        var viewModel = new IncidentFormViewModel();
        await PopulateFormOptionsAsync(viewModel);
        return View(viewModel);
    }

    /// <summary>
    /// Handles incident creation form submission, validates business rules, and persists the new incident.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(IncidentFormViewModel viewModel)
    {
        viewModel.IncidentReference = viewModel.IncidentReference.Trim();

        if (await _context.Incidents.AnyAsync(incident => incident.IncidentReference == viewModel.IncidentReference))
        {
            ModelState.AddModelError(nameof(viewModel.IncidentReference), "This incident reference already exists.");
        }

        await ValidateBusinessRulesAsync(viewModel);

        if (!ModelState.IsValid)
        {
            await PopulateFormOptionsAsync(viewModel);
            return View(viewModel);
        }

        var incident = new Incident
        {
            IncidentReference = viewModel.IncidentReference,
            Title = viewModel.Title.Trim(),
            Description = viewModel.Description.Trim(),
            IncidentDate = viewModel.IncidentDate,
            ReporterName = viewModel.ReporterName.Trim(),
            ReporterContact = viewModel.ReporterContact?.Trim(),
            CategoryId = viewModel.CategoryId,
            Status = viewModel.Status,
            Severity = viewModel.Severity,
            ResolutionNotes = viewModel.ResolutionNotes?.Trim(),
            LocationId = viewModel.LocationId,
            ReportedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier),
            CreatedAt = DateTime.UtcNow
        };

        var location = await _context.Locations.FirstOrDefaultAsync(item =>
            item.LocationId == viewModel.LocationId && item.IsActive);
        if (location is null)
        {
            ModelState.AddModelError(nameof(viewModel.LocationId), "Select a valid location.");
            await PopulateFormOptionsAsync(viewModel);
            return View(viewModel);
        }

        incident.Location = location.Name;
        incident.Details = new IncidentDetail
        {
            Witnesses = viewModel.Witnesses?.Trim(),
            ActionsTaken = viewModel.ActionsTaken?.Trim(),
            Outcome = viewModel.Outcome?.Trim()
        };

        _context.Incidents.Add(incident);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Incident created successfully.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Renders the edit form pre-populated with the existing incident data.
    /// </summary>
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var incident = await _context.Incidents
            .Include(item => item.Details)
            .FirstOrDefaultAsync(item => item.IncidentId == id);
        if (incident is null)
        {
            return NotFound();
        }

        var viewModel = ToViewModel(incident);
        await PopulateFormOptionsAsync(viewModel);
        return View(viewModel);
    }

    /// <summary>
    /// Handles the edit form submission and updates the incident and its detail record.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, IncidentFormViewModel viewModel)
    {
        if (id != viewModel.IncidentId)
        {
            return NotFound();
        }

        viewModel.IncidentReference = viewModel.IncidentReference.Trim();

        if (await _context.Incidents.AnyAsync(incident =>
                incident.IncidentReference == viewModel.IncidentReference &&
                incident.IncidentId != id))
        {
            ModelState.AddModelError(nameof(viewModel.IncidentReference), "This incident reference already exists.");
        }

        await ValidateBusinessRulesAsync(viewModel);

        if (!ModelState.IsValid)
        {
            await PopulateFormOptionsAsync(viewModel);
            return View(viewModel);
        }

        var incident = await _context.Incidents
            .Include(item => item.Details)
            .FirstOrDefaultAsync(item => item.IncidentId == id);
        if (incident is null)
        {
            return NotFound();
        }

        incident.IncidentReference = viewModel.IncidentReference;
        incident.Title = viewModel.Title.Trim();
        incident.Description = viewModel.Description.Trim();
        incident.IncidentDate = viewModel.IncidentDate;
        var location = await _context.Locations.FirstOrDefaultAsync(item =>
            item.LocationId == viewModel.LocationId && item.IsActive);
        if (location is null)
        {
            ModelState.AddModelError(nameof(viewModel.LocationId), "Select a valid location.");
            await PopulateFormOptionsAsync(viewModel);
            return View(viewModel);
        }

        incident.LocationId = viewModel.LocationId;
        incident.Location = location.Name;
        incident.ReporterName = viewModel.ReporterName.Trim();
        incident.ReporterContact = viewModel.ReporterContact?.Trim();
        incident.CategoryId = viewModel.CategoryId;
        incident.Status = viewModel.Status;
        incident.Severity = viewModel.Severity;
        incident.ResolutionNotes = viewModel.ResolutionNotes?.Trim();
        incident.UpdatedAt = DateTime.UtcNow;

        incident.Details ??= new IncidentDetail { IncidentId = incident.IncidentId };
        incident.Details.Witnesses = viewModel.Witnesses?.Trim();
        incident.Details.ActionsTaken = viewModel.ActionsTaken?.Trim();
        incident.Details.Outcome = viewModel.Outcome?.Trim();

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Incident updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Displays the delete confirmation page for an incident. Restricted to Administrators.
    /// </summary>
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var incident = await _context.Incidents
            .Include(item => item.Category)
            .Include(item => item.LocationReference)
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.IncidentId == id);

        return incident is null ? NotFound() : View(incident);
    }

    /// <summary>
    /// Confirms and permanently deletes an incident. Restricted to Administrators.
    /// </summary>
    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = "Administrator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var incident = await _context.Incidents.FindAsync(id);
        if (incident is null)
        {
            return NotFound();
        }

        _context.Incidents.Remove(incident);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Incident deleted successfully.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateFormOptionsAsync(IncidentFormViewModel viewModel)
    {
        viewModel.Categories = await _context.IncidentCategories
            .Where(category => category.IsActive)
            .OrderBy(category => category.Name)
            .Select(category => new SelectListItem
            {
                Value = category.CategoryId.ToString(),
                Text = category.Name
            })
            .ToListAsync();

        viewModel.Locations = await _context.Locations
            .Where(location => location.IsActive)
            .OrderBy(location => location.Name)
            .Select(location => new SelectListItem
            {
                Value = location.LocationId.ToString(),
                Text = location.Name
            })
            .ToListAsync();
    }

    private static IncidentFormViewModel ToViewModel(Incident incident)
    {
        return new IncidentFormViewModel
        {
            IncidentId = incident.IncidentId,
            IncidentReference = incident.IncidentReference,
            Title = incident.Title,
            Description = incident.Description,
            IncidentDate = incident.IncidentDate,
            LocationId = incident.LocationId ?? 0,
            ReporterName = incident.ReporterName,
            ReporterContact = incident.ReporterContact,
            CategoryId = incident.CategoryId,
            Status = incident.Status,
            Severity = incident.Severity,
            ResolutionNotes = incident.ResolutionNotes,
            Witnesses = incident.Details?.Witnesses,
            ActionsTaken = incident.Details?.ActionsTaken,
            Outcome = incident.Details?.Outcome
        };
    }

    private static string CsvEscape(string? value)
    {
        var text = value ?? string.Empty;
        return $"\"{text.Replace("\"", "\"\"")}\"";
    }

    private async Task ValidateBusinessRulesAsync(IncidentFormViewModel viewModel)
    {
        if (viewModel.IncidentDate > DateTime.Now)
        {
            ModelState.AddModelError(nameof(viewModel.IncidentDate), "The incident date cannot be in the future.");
        }

        if (viewModel.Status == IncidentStatus.Closed && string.IsNullOrWhiteSpace(viewModel.ResolutionNotes))
        {
            ModelState.AddModelError(nameof(viewModel.ResolutionNotes), "Resolution notes are required when an incident is closed.");
        }

        if (!await _context.IncidentCategories.AnyAsync(category =>
                category.CategoryId == viewModel.CategoryId && category.IsActive))
        {
            ModelState.AddModelError(nameof(viewModel.CategoryId), "Select an active incident category.");
        }
    }
}
