-- Apply after AddGuardians using -v app_role=<application login>.
GRANT SELECT, INSERT, UPDATE ON public."Guardians", public."StudentGuardians" TO :"app_role";
