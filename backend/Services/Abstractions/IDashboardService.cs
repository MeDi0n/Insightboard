using Insightboard.Api.Files.Parsing;
using Insightboard.Api.Models.Dashboards;

namespace Insightboard.Api.Services.Abstractions;

public interface IDashboardService
{
    Task<DashboardSpec?> GenerateAsync(Guid DashboardId, TableData parsed, int ChartCount);
    Task<DashboardSpec?> EditAsync(Guid dashboardId, string userEditText);
    Task<DashboardEditStatus> RequestEditAsync(Guid dashboardId, string userEditText);
    Task<CreateDashboardResult> CreateAsync(Stream stream, string filename, int? chartCount);
    Task<IReadOnlyCollection<DashboardListItem>> GetAll();
}
