-- Apply after AddEducationLevels using -v app_role=<application login>.
GRANT SELECT, INSERT, UPDATE, DELETE ON public."EducationLevels" TO :"app_role";
GRANT USAGE ON SEQUENCE public."EducationLevels_Id_seq" TO :"app_role";
