using SchoolSafetyManagementSystem.Models;

namespace SchoolSafetyManagementSystem.ViewModels;

/// <summary>
/// Carries all the data the dashboard view needs in a single object
/// so the controller only makes one trip to the view.
/// </summary>
public class DashboardViewModel
{
    public int TotalIncidents { get; set; }
    public int ReportedIncidents { get; set; }
    public int UnderReviewIncidents { get; set; }
    public int InProgressIncidents { get; set; }
    public int ResolvedIncidents { get; set; }
    public List<CategoryIncidentSummary> CategorySummaries { get; set; } = new();
    public List<StatusIncidentSummary> StatusSummaries { get; set; } = new();

    // Only the 5 most recent incidents are loaded here
    public List<Incident> RecentIncidents { get; set; } = new();
}

/// <summary>Incident count grouped by category name for the dashboard chart.</summary>
public class CategoryIncidentSummary
{
    public string CategoryName { get; set; } = string.Empty;
    public int IncidentCount { get; set; }
}

/// <summary>Incident count grouped by status for the dashboard chart.</summary>
public class StatusIncidentSummary
{
    public string StatusName { get; set; } = string.Empty;
    public int IncidentCount { get; set; }
}
