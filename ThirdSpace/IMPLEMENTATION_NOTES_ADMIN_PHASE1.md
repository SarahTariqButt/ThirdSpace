# ThirdSpace – Admin Phase 1 and Feed UI updates

## Included changes

- Added `User.IsSuspended` and an EF Core migration (`20261222160000_AddUserSuspension`).
- Enabled Identity roles and ensures `User` and `Admin` roles exist without duplicating them.
- Public registration explicitly assigns only the existing `User` role.
- Added a separate `/Admin/Login` using the existing Identity user store.
- Added `/Admin/Dashboard`, `/Admin/Users`, `/Admin/Posts`, `/Admin/Communities`, and `/Admin/Settings`.
- Added manual Admin assignment through the `THIRDSPACE_ADMIN_EMAIL` environment variable. The email must belong to an existing user.
- Added account suspension and restoration; suspended users are rejected at login and their existing cookie is revalidated on requests.
- Added dashboard counts and recent user/post lists from SQL Server.
- Added admin post and community deletion with related shared post interactions removed first.
- Added Explore post cards with existing post like/comment endpoints and a consistent responsive two-column desktop grid.
- Home feed now shows the signed-in user's posts and accepted friends' posts only.
- Fixed the shared interaction script selector so Home/Explore post interaction wrappers are recognized.
- Added owner-only delete controls for Home comments.

## Apply the database migration

Run from the directory containing `ThirdSpace.csproj`:

```bash
dotnet ef database update
```

This migration adds `IsSuspended` to `AspNetUsers`, defaulting existing accounts to `false`. It does not delete or reset existing data.

## Assign the first Admin

1. Make sure the intended administrator already has a normal ThirdSpace account.
2. Set an environment variable named `THIRDSPACE_ADMIN_EMAIL` to that account's email address in the environment where the application starts.
3. Start the application once. Startup ensures the Admin role exists and assigns it to that existing account.
4. Remove the environment variable after the assignment if you prefer. The role assignment remains in the database.
5. Sign in at `/Admin/Login`; the dashboard is `/Admin/Dashboard`.

Do not put an Admin password in source code or commit the environment variable to Git.

## Validation note

The build and test commands could not be executed in this environment because the .NET SDK is not installed here. After applying the migration, run:

```bash
dotnet build
dotnet test
```

Review any local compile/runtime issues before deploying. No production database was accessed or modified while preparing this archive.


## Phase 1 completion update

- User Management now supports name/username/email search, Active/Suspended filtering, profile details, recent Home and Community posts, and community memberships.
- Post Management now supports text/author/community search, source filtering, image preview links, likes/comments counts, and confirmation dialogs before deletion.
- Community Management now supports search, details pages with creator/member/post information, and confirmation before deletion.
- Settings supports updating the existing Admin Identity display name and email; it does not allow role changes.
- Admin dashboard aggregate statistics are cached briefly in IMemoryCache. The Admin community list is cached briefly. Account, post, comment, community and membership mutations invalidate related cache entries.
- State-changing Admin forms use anti-forgery tokens and Bootstrap confirmation modals. Admin actions are protected by the AdminOnly policy.
- Added resource-based CanEditOwnPost and CanDeleteOwnPost policies using the authenticated NameIdentifier claim and a post-owner authorization handler. Callers must pass the database post owner as PostOwnershipResource; client-provided owner IDs must never be trusted.
- Added ThirdSpace.Tests to the solution with generic repository CRUD, authorization policy/resource ownership, and suspension persistence tests.
