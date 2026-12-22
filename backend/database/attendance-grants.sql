-- Sessions are immutable snapshots. Attendance is corrected or logically deleted.
GRANT SELECT, INSERT ON TABLE public."CircleSessions" TO :"app_role";
GRANT SELECT, INSERT, UPDATE ON TABLE public."AttendanceRecords" TO :"app_role";
