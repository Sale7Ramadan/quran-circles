-- Draft deletion cascades from the parent. The application never deletes a period directly.
GRANT SELECT, INSERT, UPDATE ON TABLE public."CircleSuspensionPeriods" TO :"app_role";
