namespace ThirdSpace.Services.Admin
{
    public interface IAdminUserStatusService
    {
        Task<(bool Success, string Message)> SuspendAsync(
            string targetUserId,
            string adminUserId);

        Task<(bool Success, string Message)> RestoreAsync(
            string targetUserId);
    }
}
