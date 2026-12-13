# User and access administration API

The user, permission and user-role endpoints require the administrator role; see [authorization](authorization.md). Users support create, list, lookup and update. Permissions and user-role assignments support create, list, lookup, update and delete. Updates use PUT and require the complete representation described by the API request schema.

Usernames and email addresses remain unique across active and inactive users; permission keys and user/role pairs are also unique. Leading and trailing whitespace is removed from user fields and permission fields before persistence. String uniqueness follows the SQL Server column collation. A duplicate returns HTTP 409 with problem code `conflict`. User-role creation and update return 404 if either referenced user or role does not exist; a missing target record also returns 404. Deleting a permission that is assigned to a role returns 409; remove its assignments first. Invalid fields and identifiers return 400. Concurrent constraint violations can return 409 even if a prior check succeeded.

The Blazor administration menu and users dashboard card are shown only when the current session JWT contains the `admin` role. This visibility is not an authorization check: API requests are independently validated and authorized. Role changes require a new sign-in to update the JWT snapshot; see [ADR-030](adr/ADR-030-jwt-role-based-navigation.md).

## Retention decision

This template does not expose physical user deletion. Administrators deactivate accounts with `PUT /api/users/{id}` and `isActive: false`; the user record and its existing role assignments remain, and the username and email cannot be reused. Accounts can be reactivated by an administrator. A deactivated user cannot obtain a new login link, but existing JWTs remain valid until expiry, including their role claims. Removing role assignments is a separate administrative action and also does not revoke existing tokens.

No retention period, erasure workflow, legal basis, or audit trail is prescribed by this template. Deployers must establish those requirements and implement a compliant, reviewed purge or anonymization process before exposing physical deletion. The application contains an internal delete handler, but it is not an API endpoint and must not be exposed as a retention solution without that review. The SQL Server constraints and concurrent-write behavior still require integration testing against the deployment database and its collation.
