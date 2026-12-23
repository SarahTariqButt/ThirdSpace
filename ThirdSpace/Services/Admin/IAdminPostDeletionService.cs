namespace ThirdSpace.Services.Admin
{
    public interface IAdminPostDeletionService
    {
        Task<(bool Success, string Message)> DeleteHomePostAsync(int id);

        Task<(bool Success, string Message)> DeleteCommunityPostAsync(int id);
    }
}
