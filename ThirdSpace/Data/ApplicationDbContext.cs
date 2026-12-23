
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ThirdSpace.Models;

namespace ThirdSpace.Data
{
    public class ApplicationDbContext : IdentityDbContext<User>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // HOME
        public DbSet<ThirdSpace.Models.Home.Post> HomePosts { get; set; }
        public DbSet<ThirdSpace.Models.Home.Story> Stories { get; set; }

        // SHARED POST INTERACTIONS
        public DbSet<ThirdSpace.Models.Home.PostLike> PostLikes { get; set; }
        public DbSet<ThirdSpace.Models.Home.PostComment> PostComments { get; set; }

        // COMMUNITIES
        public DbSet<ThirdSpace.Models.Communities.Community> Communities { get; set; }
        public DbSet<ThirdSpace.Models.Communities.CommunityMember> CommunityMembers { get; set; }
        public DbSet<ThirdSpace.Models.Communities.Post> CommunityPosts { get; set; }

        // MARKETPLACE
        public DbSet<ThirdSpace.Models.Marketplace.Listing> Listings { get; set; }
        public DbSet<ThirdSpace.Models.Marketplace.Chat> Chats { get; set; }
        public DbSet<ThirdSpace.Models.Marketplace.ChatMessage> ChatMessages { get; set; }

        public DbSet<FriendRequest> FriendRequests { get; set; }

        public DbSet<AccountAppeal> AccountAppeals { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // ACCOUNT SUSPENSION APPEALS
            builder.Entity<AccountAppeal>(entity =>
            {
                entity.Property(a => a.Subject).HasMaxLength(160).IsRequired();
                entity.Property(a => a.Message).HasMaxLength(2000).IsRequired();
                entity.Property(a => a.Status).HasMaxLength(24).IsRequired();
                entity.Property(a => a.AdminResponse).HasMaxLength(2000);
                entity.HasOne(a => a.User).WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(a => a.ReviewedByUser).WithMany().HasForeignKey(a => a.ReviewedByUserId).OnDelete(DeleteBehavior.NoAction);
                entity.HasIndex(a => a.ReviewedByUserId);
                entity.HasIndex(a => a.UserId).IsUnique().HasDatabaseName("IX_AccountAppeals_UserId_Pending").HasFilter("[Status] = N'Pending'");
            });

            // MARKETPLACE PRICE
            builder.Entity<ThirdSpace.Models.Marketplace.Listing>()
                .Property(l => l.Price)
                .HasPrecision(18, 2);

            // FRIEND REQUESTS
            builder.Entity<FriendRequest>()
                .HasOne(f => f.Sender)
                .WithMany()
                .HasForeignKey(f => f.SenderId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<FriendRequest>()
                .HasOne(f => f.Receiver)
                .WithMany()
                .HasForeignKey(f => f.ReceiverId)
                .OnDelete(DeleteBehavior.NoAction);

            // MARKETPLACE CHAT
            builder.Entity<ThirdSpace.Models.Marketplace.Chat>()
                .HasOne(c => c.Buyer)
                .WithMany()
                .HasForeignKey(c => c.BuyerId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<ThirdSpace.Models.Marketplace.Chat>()
                .HasOne(c => c.Seller)
                .WithMany()
                .HasForeignKey(c => c.SellerId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<ThirdSpace.Models.Marketplace.ChatMessage>()
                .HasOne(m => m.Sender)
                .WithMany()
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<ThirdSpace.Models.Marketplace.Chat>()
                .HasOne(c => c.Listing)
                .WithMany()
                .HasForeignKey(c => c.ListingId)
                .OnDelete(DeleteBehavior.NoAction);

            // COMMUNITY MEMBERS
            builder.Entity<ThirdSpace.Models.Communities.CommunityMember>()
                .HasIndex(m => new { m.UserId, m.CommunityId })
                .IsUnique();

            builder.Entity<ThirdSpace.Models.Communities.Community>()
                .HasIndex(c => c.Name)
                .IsUnique();

            // HOME POSTS
            builder.Entity<ThirdSpace.Models.Home.Post>()
                .HasOne(p => p.User)
                .WithMany()
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            // COMMUNITY POSTS
            builder.Entity<ThirdSpace.Models.Communities.Post>()
                .HasOne(p => p.User)
                .WithMany()
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<ThirdSpace.Models.Communities.Post>()
                .HasOne(p => p.Community)
                .WithMany(c => c.Posts)
                .HasForeignKey(p => p.CommunityId)
                .OnDelete(DeleteBehavior.NoAction);

            // SHARED POST LIKES
            var likes = builder.Entity<ThirdSpace.Models.Home.PostLike>();

            likes.HasOne(l => l.User)
                .WithMany()
                .HasForeignKey(l => l.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            likes.HasOne(l => l.HomePost)
                .WithMany(p => p.Likes)
                .HasForeignKey(l => l.HomePostId)
                .OnDelete(DeleteBehavior.NoAction);

            likes.HasOne(l => l.CommunityPost)
                .WithMany(p => p.Likes)
                .HasForeignKey(l => l.CommunityPostId)
                .OnDelete(DeleteBehavior.NoAction);

            // A user can like a Home post only once.
            likes.HasIndex(l => new { l.HomePostId, l.UserId })
                .IsUnique()
                .HasFilter("[HomePostId] IS NOT NULL");

            // A user can like a Community post only once.
            likes.HasIndex(l => new { l.CommunityPostId, l.UserId })
                .IsUnique()
                .HasFilter("[CommunityPostId] IS NOT NULL");

            // SHARED POST COMMENTS
            var comments = builder.Entity<ThirdSpace.Models.Home.PostComment>();

            comments.HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            comments.HasOne(c => c.HomePost)
                .WithMany(p => p.Comments)
                .HasForeignKey(c => c.HomePostId)
                .OnDelete(DeleteBehavior.NoAction);

            comments.HasOne(c => c.CommunityPost)
                .WithMany(p => p.Comments)
                .HasForeignKey(c => c.CommunityPostId)
                .OnDelete(DeleteBehavior.NoAction);

            comments.HasIndex(c => c.HomePostId);

            comments.HasIndex(c => c.CommunityPostId);

            // STORIES
            builder.Entity<ThirdSpace.Models.Home.Story>()
                .HasOne(s => s.User)
                .WithMany()
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            // COMMUNITY CREATOR
            builder.Entity<ThirdSpace.Models.Communities.Community>()
                .HasOne(c => c.Creator)
                .WithMany()
                .HasForeignKey(c => c.CreatorId)
                .OnDelete(DeleteBehavior.NoAction);

            // COMMUNITY MEMBER USER
            builder.Entity<ThirdSpace.Models.Communities.CommunityMember>()
                .HasOne(m => m.User)
                .WithMany()
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            // COMMUNITY MEMBER COMMUNITY
            builder.Entity<ThirdSpace.Models.Communities.CommunityMember>()
                .HasOne(m => m.Community)
                .WithMany(c => c.Members)
                .HasForeignKey(m => m.CommunityId)
                .OnDelete(DeleteBehavior.NoAction);

            // MARKETPLACE LISTING
            builder.Entity<ThirdSpace.Models.Marketplace.Listing>()
                .HasOne(l => l.Seller)
                .WithMany()
                .HasForeignKey(l => l.SellerId)
                .OnDelete(DeleteBehavior.NoAction);

            // MARKETPLACE CHAT MESSAGE
            builder.Entity<ThirdSpace.Models.Marketplace.ChatMessage>()
                .HasOne(m => m.Chat)
                .WithMany(c => c.Messages)
                .HasForeignKey(m => m.ChatId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}
