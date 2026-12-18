-- Apply after AddTeachers using -v app_role=<application login>.
GRANT SELECT, INSERT, UPDATE ON public."Teachers", public."TeacherMosques" TO :"app_role";
