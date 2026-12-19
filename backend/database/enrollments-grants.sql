-- Apply with the migration, using the existing limited application role.
GRANT SELECT, INSERT, UPDATE ON TABLE public."StudentEnrollments" TO :"app_role";
