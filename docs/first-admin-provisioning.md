# First-administrator provisioning and recovery

This procedure creates (or repairs) the first `admin` account. It is needed
once, on a fresh database, and again whenever administrative access is lost.

## Prerequisites

- All EF migrations are applied to the target database.
- A recent database backup exists (see `docs/deployment.md`).
- You have `sqlcmd` access to the database, or SQL Server Management Studio.

## Provision

1. Edit the variables at the top of `docs/sql/bootstrap-first-admin.sql`
   (`@Email`, `@Username`, `@DisplayName`).
2. Run the script against the application database:

   ```powershell
   sqlcmd -S <server> -d <database> -i docs/sql/bootstrap-first-admin.sql
   ```

   The script is idempotent: it creates the `admin` role if missing, creates or
   reactivates the user, and ensures the user-role assignment exists.
3. Request a login link for that email address and sign in. Roles are issued at
   sign-in, so a new login link is required even if the user had one before.
4. Immediately create at least one second administrator, so a single lost
   mailbox cannot lock you out.

## Recovery

Loss of admin access happens when the last active admin user is deactivated or
loses the `admin` role. The application guards against this: it refuses to
deactivate the last active admin, to remove the last `admin` user-role
assignment, and to delete or rename the system `admin` role.

If access is still lost (for example through direct database changes or data
loss), re-run the provisioning script. It reactivates the user and restores the
assignment without duplicating rows.

## Notes

- The script intentionally does not assign permissions: all administration
  endpoints authorize on the `admin` role itself. Assign feature permissions
  (such as `documents.view`) through the administration UI afterwards if the
  administrator also needs document access.
- Keep `@Email` on a mailbox that outlives individual employees (or provision a
  second admin) to avoid repeating this procedure.
