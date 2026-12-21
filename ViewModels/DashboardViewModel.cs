using SchoolSafetyManagementSystem.Models;

namespace SchoolSafetyManagementSystem.ViewModels;

public class DashboardViewModel
{
    public int TotalIncidents { get; set; }

    public int ReportedIncidents { get; set; }

    public int UnderReviewIncidents { get; set; }

    public int InProgressIncidents { get; set; }

    public int ResolvedIncidents { get; set; }

    public List<CategoryIncidentSummary> CategorySummaries { get; set; } = new();

    public List<StatusIncidentSummary> StatusSummaries { get; set; } = new();

    public List<Incident> RecentIncidents { get; set; } = new();
}

public class CategoryIncidentSummary
{
    public string CategoryName { get; set; } = string.Empty;

    public int IncidentCount { get; set; }
}

public class StatusIncidentSummary
{
    public string StatusName { get; set; } = string.Empty;

    public int IncidentCount { get; set; }
}
