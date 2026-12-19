-- Apply with the migration, using the existing limited application role.
GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE public."Circles", public."CircleSchedules" TO :"app_role";
GRANT SELECT, INSERT, UPDATE ON TABLE public."CircleTeachers" TO :"app_role";
