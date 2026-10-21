using Insightboard.Api.Files.Parsing;
using Insightboard.Api.Models.Dashboards;

namespace Insightboard.Api.Services.Abstractions;

public interface IDashboardService
{
    Task<DashboardSpec?> GenerateAsync(Guid DashboardId, TableData parsed);
    Task<CreateDashboardResult> CreateAsync(Stream stream, string filename);
    Task<IReadOnlyCollection<DashboardListItem>> GetAll();
}
