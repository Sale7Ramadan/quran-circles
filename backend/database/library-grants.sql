-- Only the three library tables used by the application.
GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE
    public."EducationalCategories", public."EducationalContents", public."EducationalSections"
    TO :"app_role";
