-- Examination history is retained; questions are replaced by hard delete inside the exam aggregate.
GRANT SELECT, INSERT, UPDATE ON TABLE public."Examinations" TO :"app_role";
GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE public."ExaminationQuestions" TO :"app_role";
