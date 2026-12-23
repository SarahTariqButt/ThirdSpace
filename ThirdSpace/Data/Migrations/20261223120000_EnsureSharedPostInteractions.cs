using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ThirdSpace.Data.Migrations
{
    public partial class EnsureSharedPostInteractions : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Some existing installations created these tables using an earlier,
            // separately generated migration. Never drop or recreate those tables.
            migrationBuilder.Sql(@"
IF OBJECT_ID(N'[dbo].[PostLikes]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PostLikes] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_PostLikes] PRIMARY KEY,
        [HomePostId] int NULL,
        [CommunityPostId] int NULL,
        [UserId] nvarchar(450) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [FK_PostLikes_HomePosts_HomePostId] FOREIGN KEY ([HomePostId]) REFERENCES [dbo].[HomePosts] ([Id]),
        CONSTRAINT [FK_PostLikes_CommunityPosts_CommunityPostId] FOREIGN KEY ([CommunityPostId]) REFERENCES [dbo].[CommunityPosts] ([Id]),
        CONSTRAINT [FK_PostLikes_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id])
    );
    CREATE UNIQUE INDEX [IX_PostLikes_HomePostId_UserId] ON [dbo].[PostLikes] ([HomePostId], [UserId]) WHERE [HomePostId] IS NOT NULL;
    CREATE UNIQUE INDEX [IX_PostLikes_CommunityPostId_UserId] ON [dbo].[PostLikes] ([CommunityPostId], [UserId]) WHERE [CommunityPostId] IS NOT NULL;
    CREATE INDEX [IX_PostLikes_UserId] ON [dbo].[PostLikes] ([UserId]);
END
ELSE IF COL_LENGTH('dbo.PostLikes','HomePostId') IS NULL
     OR COL_LENGTH('dbo.PostLikes','CommunityPostId') IS NULL
     OR COL_LENGTH('dbo.PostLikes','UserId') IS NULL
     OR COL_LENGTH('dbo.PostLikes','Id') IS NULL
     OR COL_LENGTH('dbo.PostLikes','CreatedAt') IS NULL
BEGIN
    THROW 51000, 'Existing PostLikes schema differs from ThirdSpace shared interactions. Back up and reconcile its columns before continuing.', 1;
END;

IF OBJECT_ID(N'[dbo].[PostComments]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PostComments] (
        [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_PostComments] PRIMARY KEY,
        [HomePostId] int NULL,
        [CommunityPostId] int NULL,
        [UserId] nvarchar(450) NOT NULL,
        [Content] nvarchar(1000) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [FK_PostComments_HomePosts_HomePostId] FOREIGN KEY ([HomePostId]) REFERENCES [dbo].[HomePosts] ([Id]),
        CONSTRAINT [FK_PostComments_CommunityPosts_CommunityPostId] FOREIGN KEY ([CommunityPostId]) REFERENCES [dbo].[CommunityPosts] ([Id]),
        CONSTRAINT [FK_PostComments_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id])
    );
    CREATE INDEX [IX_PostComments_HomePostId] ON [dbo].[PostComments] ([HomePostId]);
    CREATE INDEX [IX_PostComments_CommunityPostId] ON [dbo].[PostComments] ([CommunityPostId]);
    CREATE INDEX [IX_PostComments_UserId] ON [dbo].[PostComments] ([UserId]);
END
ELSE IF COL_LENGTH('dbo.PostComments','HomePostId') IS NULL
     OR COL_LENGTH('dbo.PostComments','CommunityPostId') IS NULL
     OR COL_LENGTH('dbo.PostComments','UserId') IS NULL
     OR COL_LENGTH('dbo.PostComments','Id') IS NULL
     OR COL_LENGTH('dbo.PostComments','Content') IS NULL
     OR COL_LENGTH('dbo.PostComments','CreatedAt') IS NULL
BEGIN
    THROW 51001, 'Existing PostComments schema differs from ThirdSpace shared interactions. Back up and reconcile its columns before continuing.', 1;
END;");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Preserve existing interaction data on rollback, since either table
            // may predate this migration.
        }
    }
}
