namespace ThirdSpace.Services.Admin
{
    public class AdminDashboardSummary
    {
        public int TotalUsers { get; set; }
        public int TotalPosts { get; set; }
        public int TotalCommunities { get; set; }
        public int TotalComments { get; set; }
        public List<AdminRecentUser> RecentRegistrations { get; set; } = new();
        public List<AdminRecentPost> RecentPosts { get; set; } = new();
    }

    public class AdminRecentUser
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? ProfilePicture { get; set; }
        public DateTime JoinedAt { get; set; }
        public bool IsSuspended { get; set; }
        public string Role { get; set; } = string.Empty;
    }

    public class AdminRecentPost
    {
        public int Id { get; set; }
        public string Source { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string? ImagePath { get; set; }
        public string AuthorName { get; set; } = string.Empty;
        public string? AuthorProfilePicture { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
