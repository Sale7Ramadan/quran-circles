-- Run with psql after AddMosquesAndAdminAssignments, using -v app_role=<application login>.
GRANT SELECT, INSERT, UPDATE ON
    public."Mosques", public."MosqueAdmins"
    TO :"app_role";
