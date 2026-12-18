-- Apply after AddStudents using -v app_role=<application login>.
GRANT SELECT, INSERT, UPDATE ON public."Students", public."StudentMosques" TO :"app_role";
