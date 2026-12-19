-- Foundation permissions; retention cleanup DELETE is granted with its M-07 implementation.
GRANT SELECT, INSERT, UPDATE ON TABLE public."Notifications", public."UserDevices", public."NotificationOutbox" TO :"app_role";
