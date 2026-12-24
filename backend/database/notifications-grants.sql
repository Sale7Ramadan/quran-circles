-- Foundation permissions; retention cleanup DELETE is granted in notifications-cleanup-grants.sql.
GRANT SELECT, INSERT, UPDATE ON TABLE public."Notifications", public."UserDevices", public."NotificationOutbox" TO :"app_role";
