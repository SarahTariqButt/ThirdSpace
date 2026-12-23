namespace ThirdSpace.Services.Admin
{
    public interface IAdminStatisticsService
    {
        Task<AdminDashboardSummary> GetDashboardSummaryAsync();
    }
}
