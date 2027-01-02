-- Teacher check-ins are append-only through the application role.
SELECT to_regclass('public."TeacherCheckIns"') IS NOT NULL AS has_teacher_checkins \gset
\if :has_teacher_checkins
GRANT SELECT, INSERT ON TABLE public."TeacherCheckIns" TO :"app_role";
\endif
