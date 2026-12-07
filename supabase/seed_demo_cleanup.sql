-- Removes the demo data added by seed_demo.sql. Real users are not touched:
-- only rows linked to @demo.speakeasy.pk accounts or demo content are deleted.
BEGIN;
DELETE FROM support_messages WHERE parent_email LIKE '%@demo.speakeasy.pk';
DELETE FROM parents WHERE email LIKE '%@demo.speakeasy.pk';        -- cascades to children, attempts, links, appointments, ratings, deletion requests
DELETE FROM therapists WHERE email LIKE '%@demo.speakeasy.pk';     -- cascades to their links, appointments, ratings
DELETE FROM announcements WHERE title IN ('نئی کہانیاں شامل', 'Scheduled maintenance');
DELETE FROM daily_tips WHERE title_ur IN ('آئینے کے سامنے مشق', 'روزانہ دس منٹ', 'تعریف کریں', 'کہانی سنائیں', 'غلطی نہ دہرائیں');
COMMIT;
-- Sounds and content items are kept because real content may have been added to them.
