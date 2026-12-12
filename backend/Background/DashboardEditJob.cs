namespace Insightboard.Api.Background;

public class DashboardEditJob : DashboardJob
{
    public required string UserEditText { get; set; }
}
