-- 019: notifications on devices (specs/019 data-model.md).
CREATE TABLE push_device (
    channel_id bigint PRIMARY KEY REFERENCES channel (id) ON DELETE CASCADE,
    session_id bigint NULL UNIQUE REFERENCES session (id) ON DELETE CASCADE, -- null once the session lapsed through disuse
    endpoint text NOT NULL CHECK (length(endpoint) BETWEEN 1 AND 2048 AND endpoint LIKE 'https://%'),
    endpoint_hash bytea NOT NULL UNIQUE CHECK (length(endpoint_hash) = 32), -- one account per device
    p256dh bytea NOT NULL CHECK (length(p256dh) = 65),
    auth bytea NOT NULL CHECK (length(auth) = 16),
    name text NOT NULL CHECK (length(name) BETWEEN 1 AND 60)
);

-- A device that goes, for example with its session, takes its channel along (research R3).
CREATE FUNCTION push_device_drop_channel() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    DELETE FROM channel WHERE id = OLD.channel_id;
    RETURN NULL;
END $$;
CREATE TRIGGER push_device_drop_channel AFTER DELETE ON push_device FOR EACH ROW EXECUTE FUNCTION push_device_drop_channel();

-- 003's limit of 5, now per type: email addresses and devices do not count toward each other (FR-003a).
CREATE OR REPLACE FUNCTION channel_limit_check() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    PERFORM pg_advisory_xact_lock(hashtext('channel:' || NEW.subscriber));
    IF (SELECT count(*) FROM channel WHERE subscriber = NEW.subscriber AND type = NEW.type) > 5 THEN
        RAISE EXCEPTION 'subscriber % has more than 5 channels of type %', NEW.subscriber, NEW.type
            USING ERRCODE = '23514', CONSTRAINT = 'channel_limit';
    END IF;
    RETURN NULL;
END $$;
