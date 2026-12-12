namespace Insightboard.Api.Background;

public abstract class DashboardJob
{
    public required Guid DashboardId { get; set; }
}
