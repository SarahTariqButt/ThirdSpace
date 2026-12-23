namespace ThirdSpace.ViewModels.Admin
{
    public class AdminUserListItem
    {
        public string Id { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? ProfilePicture { get; set; }
        public DateTime JoinedAt { get; set; }
        public string Roles { get; set; } = string.Empty;
        public bool IsSuspended { get; set; }
    }

    public class AdminUserDetails
    {
        public AdminUserListItem User { get; set; } = new();
        public List<AdminUserPostItem> Posts { get; set; } = new();
        public List<AdminMembershipItem> Memberships { get; set; } = new();
    }

    public class AdminUserPostItem
    {
        public int Id { get; set; }
        public string Source { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class AdminMembershipItem
    {
        public int CommunityId { get; set; }
        public string CommunityName { get; set; } = string.Empty;
        public DateTime JoinedAt { get; set; }
    }

    public class AdminPostListItem
    {
        public int Id { get; set; }
        public string Source { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string? ImagePath { get; set; }
        public string AuthorName { get; set; } = string.Empty;
        public string? AuthorProfilePicture { get; set; }
        public string AuthorEmail { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int Likes { get; set; }
        public int Comments { get; set; }
    }

    public class AdminCommunityListItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? ImagePath { get; set; }
        public string CreatorName { get; set; } = string.Empty;
        public string? CreatorProfilePicture { get; set; }
        public DateTime CreatedAt { get; set; }
        public int MemberCount { get; set; }
        public int PostCount { get; set; }
    }

    public class AdminCommunityDetails
    {
        public AdminCommunityListItem Community { get; set; } = new();
        public List<AdminCommunityMemberItem> Members { get; set; } = new();
        public List<AdminPostListItem> Posts { get; set; } = new();
    }

    public class AdminCommunityMemberItem
    {
        public string UserId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? ProfilePicture { get; set; }
        public DateTime JoinedAt { get; set; }
    }
}
