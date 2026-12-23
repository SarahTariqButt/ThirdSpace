# ThirdSpace — consolidated final project

## Contents

This source archive includes the complete ASP.NET Core MVC project, the existing test project, static assets, the original uploaded media supplied with the starting project, and the latest code changes. It preserves the original dark ThirdSpace UI and .NET 8 / SQL Server stack. It is not a database backup, and does not contain production configuration or credentials.

### Included and consolidated

- Registration and login, existing User role, Admin dashboard redirection after an administrator signs in.
- Separate Admin login and dashboard, search/filter users, account details, suspend/restore user, post moderation, community management, account settings and cached estimates.
- Home feed (own and accepted friends' posts), Explore feed (all Home posts), community feed, community details and My Posts.
- Post likes, counts, comments, editing/deleting authorized posts and comments, consistent three-dot menus and comment avatar handling.
- Dedicated Edit Post and Edit Comment pages. Home post editor can preview, keep, replace or remove the image. Community post editor retains its original title/body structure.
- Original profile, stories, friend requests, marketplace, chat and notifications code.
- Marketplace listing edit/details pages and owner controls for availability and deletion, using the existing server actions.
- Role-based and resource/claim-based authorization, cache, and xUnit tests for repository CRUD, authorization, suspension and interaction model/persistence.
- Database migration for missing shared likes/comments tables, and the previous suspension migration.

## First run (Windows / Visual Studio, .NET 8)

1. Extract the archive to a new folder. Keep your previous project as a backup, including its `wwwroot/uploads` folder. If the previous project has newer uploads, merge them into the corresponding new folders; do not overwrite or delete your original files.
2. Open `ThirdSpace/ThirdSpace.sln` inside the extracted folder, or open a terminal in the folder containing `ThirdSpace.csproj`.
3. Confirm that your SQL Server connection in `appsettings.json` points to the intended database. The existing local Windows LocalDB connection is unchanged.
4. Back up the database before updating it. Run the following:

   ```powershell
   dotnet restore ThirdSpace.sln
   dotnet build ThirdSpace.sln
   dotnet test ThirdSpace.sln --no-build
   dotnet ef database update --project ThirdSpace.csproj --startup-project ThirdSpace.csproj
   dotnet run --project ThirdSpace.csproj --launch-profile https
   ```

   If the EF CLI is missing, install the matching 8.x tool before running the migration:

   ```powershell
   dotnet tool install --global dotnet-ef --version 8.0.18
   ```

   If HTTPS development certificate issues occur, use Visual Studio's IIS Express/HTTP profile or trust your existing development certificate.

5. Open the address shown by `dotnet run`.

### Database note (important)

The source originally lacked an applied migration in its history for `PostLikes` and `PostComments`. A new migration, `20261223120000_EnsureSharedPostInteractions`, creates the tables only if missing. Existing compatible tables and rows are preserved. If it reports an incompatible older schema, stop and retain the database backup; the existing database needs a schema-specific reconciliation before proceeding. Do not run the old SQLQuery*.sql files as setup scripts or drop/recreate your database. The corrective migration snapshot is included for future EF migrations. Its Down method intentionally does not drop pre-existing interaction tables.

### Administrator

- If you already assigned Admin in the database, use that existing account. The normal login now redirects an Admin to the dashboard. You can also use the separate Admin login from the normal login page or `/Admin/Login`.
- For first-time setup, register a normal account using the intended administrator's email, sign out, stop the app, then set the following only in the terminal that starts the application:

  ```powershell
  $env:THIRDSPACE_ADMIN_EMAIL = "your-existing-admin-email@example.com"
  dotnet run --project ThirdSpace.csproj
  ```

  Once the existing account has been assigned Admin, the role remains in the database. Stop the app and remove the environment variable if desired. Sign in again with the intended account's existing password. No default Admin password is created or exposed.

### Azure

Keep your existing GitHub deployment workflow and Azure production connection string. The included separate thirdspace-ci.yml workflow runs build and tests on GitHub without deploying or accessing the database. This archive does not create or overwrite cloud credentials, and does not run migrations against production automatically. Apply the new migration to the intended database after backup and testing before deploying. Persist existing uploads when deploying (including the project's `wwwroot/uploads` files); cloud disk or storage arrangements are deployment-specific.

## Verification and limitations

- Passed: dependency-free JavaScript logic checks in `verification/check-client.mjs` (mock browser controls, image keep/remove/undo/replace, error handling, like count, CSRF-token use, expired session).
- Passed: Node syntax checks for 11 plain script blocks/files, JSON/config and project XML parsing, literal MVC controller/action references, required views and static asset references (generated scoped CSS is produced by MSBuild).
- Fixed: unescaped Razor CSS directive, literal malformed C# using directive, missing HomePost alias, some raw dates, malformed text encoding and missing Marketplace views.
- Blocked: the .NET SDK and SQL Server are not installed in the review environment; the actual build, xUnit tests, Razor compilation, SQL migration execution and end-to-end browser test must run on the user's machine. A browser launch was attempted but Chromium's executable was unavailable. Do not treat this ZIP as fully end-to-end tested.
- The archive uses the existing architecture and previous project data model. It does not add separate comment-like/reply tables (post likes and post comments are included). Removed or replaced post/listing images remain on disk unless an existing moderation cleanup safely removes them.

## Manual smoke test (use test accounts and a test database)

- Register two normal users. Log in and out. Confirm normal users cannot open Admin screens.
- Add friends, create text/image posts, verify Home vs Explore visibility. Like/unlike, add/edit/delete a comment, change/remove a post image, edit/delete a post. Log in as the other account and confirm owner-only edit/delete.
- Create/join/leave a community, post in it, verify all actions in Communities and My Posts, and open/close comments.
- Update your profile picture; verify Home, Explore and Communities headers and comment avatars.
- Create a story, view it, and delete your own story. Verify expiry and notifications.
- Create a Marketplace listing, search, open details, edit photo/details, mark sold/available, start a chat from another user, send messages and mark read. Delete a test listing and confirm its related chats are handled.
- Sign in with Admin, verify dashboard totals, filters, user details, suspension/restoration (use a test user), post/community deletion and settings.
- Run the repository, authorization, interaction and suspension tests.

No actual production database or deployed application was accessed or modified during preparation.
