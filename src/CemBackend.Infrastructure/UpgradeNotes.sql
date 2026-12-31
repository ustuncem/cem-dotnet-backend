-- Run once on the original id/title Notes schema. Existing rows have no creation history.
BEGIN;

ALTER TABLE notes
    ADD COLUMN due_on date,
    ADD COLUMN created_at_utc timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ADD COLUMN updated_at_utc timestamptz,
    ADD COLUMN deleted_at_utc timestamptz;
ALTER TABLE notes ALTER COLUMN created_at_utc DROP DEFAULT;

CREATE TABLE outbox_messages (
    id uuid CONSTRAINT "PK_outbox_messages" PRIMARY KEY,
    occurred_on_utc timestamptz NOT NULL,
    event_type text NOT NULL,
    content jsonb NOT NULL,
    processed_on_utc timestamptz,
    next_attempt_utc timestamptz,
    attempts integer NOT NULL,
    error text
);

CREATE INDEX "IX_outbox_messages_next_attempt_utc_id"
    ON outbox_messages (next_attempt_utc, id) WHERE next_attempt_utc IS NOT NULL;

COMMIT;
