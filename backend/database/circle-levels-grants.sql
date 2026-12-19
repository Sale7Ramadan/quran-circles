-- Apply with the migration, using the existing limited application role.
GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE public."CircleLevels" TO :"app_role";
