THIRDSPACE - HOME + COMMUNITIES LIKE/COMMENT UPDATE

This patch adds Facebook/Instagram-style post interactions to Home and Communities.

FILES TO COPY (keep the same relative paths):
- ThirdSpace/Controllers/HomeController.cs
- ThirdSpace/Controllers/CommunityController.cs
- ThirdSpace/Data/ApplicationDbContext.cs
- ThirdSpace/Models/Home/Post.cs
- ThirdSpace/Models/Home/PostLike.cs
- ThirdSpace/Models/Home/PostComment.cs
- ThirdSpace/Models/Communities/Post.cs
- ThirdSpace/Models/Communities/CommunityPostLike.cs (new)
- ThirdSpace/Models/Communities/CommunityPostComment.cs (new)
- ThirdSpace/Repository/HomePostRepository.cs
- ThirdSpace/Views/Home/Index.cshtml
- ThirdSpace/Views/Communities/Index.cshtml
- ThirdSpace/Views/Communities/Details.cshtml
- ThirdSpace/Views/Communities/_CommunityPostCard.cshtml (new)
- ThirdSpace/Views/Shared/_PostInteractionsScripts.cshtml (new)
- ThirdSpace/wwwroot/js/post-interactions.js (new)

DATABASE:
Your existing AddPostLikesAndComments migration creates the Home post tables with PostId.
Keep that migration and its existing tables unchanged. This patch deliberately keeps Home likes/comments
in PostLikes/PostComments and adds separate CommunityPostLikes/CommunityPostComments tables, so the
existing Home data is not renamed or discarded.

After copying the files, open Visual Studio > Tools > NuGet Package Manager > Package Manager Console.
Make sure the Default project is ThirdSpace, then run:

Add-Migration AddCommunityPostInteractions
Update-Database

The new migration should create CommunityPostLikes and CommunityPostComments with foreign keys to
CommunityPosts and AspNetUsers. Do not delete or rerun AddPostLikesAndComments if it has already been applied.

FUNCTIONALITY:
- Likes toggle without refreshing; each user can like a post once.
- Comments are collapsed by default and open when Comment or the comment count is clicked.
- Existing comments, author, avatar, and timestamp are displayed when expanded.
- New comments are posted with AJAX and counts update immediately.
- Delete appears only on the current user's comments; the controller also enforces ownership.
- Home and Community post types use their own tables and share the same AJAX endpoint names.
- Interaction markup uses Bootstrap 5 classes; no custom CSS was added to Details.cshtml or the Community post partial.

VALIDATION NOTE:
The execution environment used to prepare this patch does not have the .NET SDK installed, so a local
`dotnet build` could not be run here. Build the solution in Visual Studio after applying the migration.


ADMIN PHASE 1 - COMPLETED IMPLEMENTATION NOTES

Admin routes:
- /Admin/Login
- /Admin/Dashboard
- /Admin/Users
- /Admin/Posts
- /Admin/Communities
- /Admin/Settings

Admin dashboard statistics and community listing use IMemoryCache. Relevant account, post, comment, community and membership changes invalidate the corresponding cache entries.

The Admin role is created at startup if missing. To promote an existing account, set THIRDSPACE_ADMIN_EMAIL to the email of an existing account before starting the app once. No password is stored or created by this mechanism. Remove the environment variable after the role assignment. Public registration continues to assign only User.

Suspension is checked during normal login and on authenticated cookie validation. The existing IsSuspended column is preserved by the included no-op migration because it was already present in the database used during this update. Do not reset or recreate the database.

Admin post and community delete operations are protected by AdminOnly and anti-forgery validation. Related shared post likes/comments and community memberships are removed before parent records. Home post image files are deleted only when they are local uploads and no longer referenced by another Home post.

A ThirdSpace.Tests xUnit project has been added to the solution. It contains generic repository CRUD tests, authorization policy tests including resource ownership checks, and suspension persistence tests.

After opening ThirdSpace.sln in Visual Studio, restore NuGet packages, build the solution, and run the tests. The current authoring environment did not contain the .NET SDK, so a local dotnet build/test could not be executed here.
