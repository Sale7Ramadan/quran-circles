-- Retention cleanup deletes expired notifications and their outbox rows only.
GRANT DELETE ON TABLE public."Notifications", public."NotificationOutbox" TO :"app_role";
