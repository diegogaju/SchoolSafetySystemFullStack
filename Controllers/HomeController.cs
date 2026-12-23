using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using SchoolSafetyManagementSystem.Data;
using SchoolSafetyManagementSystem.Models;
using SchoolSafetyManagementSystem.ViewModels;
using System.Diagnostics;

namespace SchoolSafetyManagementSystem.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Builds and displays the main dashboard with incident counts by status,
        /// category summaries, and the 5 most recent incidents.
        /// </summary>
        public async Task<IActionResult> Index()
        {
            var statusSummaries = await _context.Incidents
                .AsNoTracking()
                .GroupBy(incident => incident.Status)
                .Select(group => new
                {
                    Status = group.Key,
                    IncidentCount = group.Count()
                })
                .ToListAsync();

            var dashboard = new DashboardViewModel
            {
                TotalIncidents = await _context.Incidents.CountAsync(),
                ReportedIncidents = await _context.Incidents.CountAsync(incident => incident.Status == IncidentStatus.Reported),
                UnderReviewIncidents = await _context.Incidents.CountAsync(incident => incident.Status == IncidentStatus.UnderReview),
                InProgressIncidents = await _context.Incidents.CountAsync(incident => incident.Status == IncidentStatus.InProgress),
                ResolvedIncidents = await _context.Incidents.CountAsync(incident => incident.Status == IncidentStatus.Resolved),
                CategorySummaries = await _context.Incidents
                    .AsNoTracking()
                    .GroupBy(incident => incident.Category!.Name)
                    .Select(group => new CategoryIncidentSummary
                    {
                        CategoryName = group.Key,
                        IncidentCount = group.Count()
                    })
                    .OrderByDescending(summary => summary.IncidentCount)
                    .ToListAsync(),
                StatusSummaries = statusSummaries
                    .Select(summary => new StatusIncidentSummary
                    {
                        StatusName = summary.Status.ToString(),
                        IncidentCount = summary.IncidentCount
                    })
                    .OrderBy(summary => summary.StatusName)
                    .ToList(),
                RecentIncidents = await _context.Incidents
                    .Include(incident => incident.Category)
                    .Include(incident => incident.LocationReference)
                    .AsNoTracking()
                    .OrderByDescending(incident => incident.IncidentDate)
                    .Take(5)
                    .ToListAsync()
            };

            return View(dashboard);
        }

        /// <summary>
        /// Displays all incident categories ordered alphabetically.
        /// </summary>
        public async Task<IActionResult> Categories()
        {
            return View(await _context.IncidentCategories
                .AsNoTracking()
                .OrderBy(category => category.Name)
                .ToListAsync());
        }

        /// <summary>
        /// Displays all school locations ordered alphabetically.
        /// </summary>
        public async Task<IActionResult> Locations()
        {
            return View(await _context.Locations
                .AsNoTracking()
                .OrderBy(location => location.Name)
                .ToListAsync());
        }

        /// <summary>
        /// Returns the privacy policy page.
        /// </summary>
        public IActionResult Privacy()
        {
            return View();
        }

        /// <summary>
        /// Returns the error view with the current request ID for diagnostics.
        /// </summary>
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
