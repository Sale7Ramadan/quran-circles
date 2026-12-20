-- Recitation history is retained; only logical deletion is allowed to the application.
GRANT SELECT, INSERT, UPDATE ON TABLE public."RecitationRecords" TO :"app_role";
