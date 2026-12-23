namespace ThirdSpace.Services.Admin
{
    public interface IAdminCommunityDeletionService
    {
        Task<(bool Success, string Message)> DeleteCommunityAsync(int id);
    }
}
