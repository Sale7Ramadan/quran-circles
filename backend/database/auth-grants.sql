-- Apply after AddAuditLogs with the same psql app_role variable as identity-grants.sql.
GRANT SELECT, INSERT ON public."AuditLogs" TO :"app_role";
GRANT USAGE ON SEQUENCE public."AuditLogs_Id_seq" TO :"app_role";
GRANT DELETE ON public."RefreshTokens" TO :"app_role";
