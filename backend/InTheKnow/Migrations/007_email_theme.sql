-- 012: the account's email theme (specs/012 data-model.md).
ALTER TABLE account ADD COLUMN email_theme text NOT NULL DEFAULT 'device'
    CHECK (email_theme IN ('device', 'light', 'dark'));
