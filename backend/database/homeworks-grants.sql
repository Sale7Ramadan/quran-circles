-- Homework history is retained; only logical deletion is allowed to the application.
GRANT SELECT, INSERT, UPDATE ON TABLE public."HomeworkRecords" TO :"app_role";
