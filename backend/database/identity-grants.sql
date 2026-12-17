-- Run with psql as the migration owner, passing -v app_role=<application login>.
GRANT USAGE ON SCHEMA public TO :"app_role";

GRANT SELECT ON
    public."AspNetRoles", public."AspNetRoleClaims", public."AspNetUserClaims",
    public."AspNetUserLogins", public."AspNetUserTokens", public."__EFMigrationsHistory"
    TO :"app_role";

GRANT SELECT, INSERT, UPDATE ON
    public."AspNetUsers", public."UserSessions", public."RefreshTokens"
    TO :"app_role";

GRANT SELECT, INSERT, DELETE ON public."AspNetUserRoles" TO :"app_role";
