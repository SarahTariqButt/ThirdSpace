# ThirdSpace Suspension and Appeals

## User flow
1. An administrator suspends an account and records a reason.
2. A suspended user enters their email and password on the normal login page.
3. ASP.NET Core Identity verifies the password and applies its lockout rules without issuing an authenticated cookie.
4. The user sees the suspension reason/date and the latest appeal status.
5. A protected, time-limited token is bound to the user, security stamp, and specific suspension event.
6. The user may submit one pending appeal. The database filtered unique index prevents concurrent duplicate pending appeals.
7. A rejected appeal remains in history and the user may submit another appeal after signing in again.

## Admin flow
1. Open Admin > User Management to suspend or restore accounts. A reason can be entered on the user details page.
2. Open Admin > Suspension Appeals to filter and review appeals.
3. Approving an appeal restores the account and records the administrator, response, and review timestamp.
4. Rejecting an appeal requires an explanation and leaves the account suspended.
5. Direct restoration from User Management also closes any pending appeal as approved.
6. The user's last suspension reason/date are retained for audit display; a later suspension replaces them with the new suspension details.

## Database migration
The project includes these relevant migrations in order:
- `20261222160000_AddUserSuspension`
- `20261223120000_EnsureSharedPostInteractions`
- `20261223133000_AddSuspensionAppeals`

Do not delete, rename, or manually recreate these migrations. Back up the database first. Then, from the folder containing `ThirdSpace.csproj`, run:

```powershell
dotnet restore ThirdSpace.csproj
dotnet ef database update --project ThirdSpace.csproj --startup-project ThirdSpace.csproj
```

If you use Visual Studio Package Manager Console, set the Default project to `ThirdSpace` and run `Update-Database`.

## Security and limitations
- Appeal submissions require a valid password and an unexpired Data Protection token.
- The token is bound to the user's current security stamp and suspension timestamp, so an old token cannot be reused after restoration or a new suspension.
- One pending appeal per user is enforced by a SQL Server filtered unique index.
- State-changing admin endpoints require the AdminOnly policy and anti-forgery validation.
- Suspended authenticated cookies are rejected during cookie validation.
- No email delivery is configured. Users see a decision the next time they enter their credentials on the login page.
