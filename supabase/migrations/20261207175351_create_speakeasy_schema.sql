/*
# Create SpeakEasy schema (admin panel + mobile app backend)

1. Purpose
SpeakEasy is an Urdu articulation speech-therapy system. This migration creates the
application tables the admin panel (ASP.NET Core 8 MVC) and the FastAPI backend share.
The public schema was previously empty.

2. New Tables
- admins: admin panel accounts with roles (SuperAdmin, ContentReviewer, SupportAgent),
  bcrypt/ASP.NET hashed passwords, lockout counters.
- therapists: therapist applications and approved profiles. status drives whether the
  Therapist app may be used (only Approved). doctor_code is shown/regenerated in admin.
- parents: parent accounts (email or Google sign-in), can be suspended.
- children: children of parents, read-only progress surfaced in admin.
- therapist_links: therapist-parent/child link requests (Requested/Active/Ended).
- appointments: bookings between therapist and child, with status and fee.
- therapist_ratings: parent ratings and written reviews; abusive ones can be hidden.
- sounds: Urdu sounds library (letter, IPA, example word).
- content_items: practice items per sound and level (1 Words .. 5 Story), Urdu RTL text,
  transliteration, audio url, expected scoring text, validated-by-therapist flag, and a
  publish workflow status (Draft / InReview / Published / Archived) with version number.
- content_reviews: review comments/state changes for the publish workflow.
- practice_attempts: every practice attempt by a child with accuracy and pass/fail.
- daily_tips: daily tip shown in the parent app.
- announcements: broadcast notifications sent by admins, with audience and history.
- support_messages: support inbox (Open/Resolved) with assignment and reply.
- deletion_requests: parent account deletion requests with confirm-and-delete flow.
- audit_logs: one entry per admin action (who did what and when).
- app_settings: key/value store for privacy policy text, about page, email templates.

3. Security
- RLS is ENABLED on every table with NO public policies, so anon/authenticated Data API
  access is deny-by-default: this is admin-only data.
- service_role is granted full CRUD (server-side backends use it).
- No sequence grants needed: primary keys are uuid with gen_random_uuid() defaults.

4. Notes
- No DROP or destructive statements. Idempotent via IF NOT EXISTS.
- Admin passwords are stored as salted hashes produced by ASP.NET Core Identity
  (PasswordHasher<T>) - never plaintext.
*/

CREATE TABLE IF NOT EXISTS admins (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  email text NOT NULL UNIQUE,
  full_name text NOT NULL,
  password_hash text NOT NULL,
  role text NOT NULL DEFAULT 'SuperAdmin',
  is_active boolean NOT NULL DEFAULT true,
  failed_login_count int NOT NULL DEFAULT 0,
  locked_until timestamptz,
  created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS therapists (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  full_name text NOT NULL,
  email text NOT NULL UNIQUE,
  phone text,
  city text,
  qualification text,
  specialization text,
  license_number text,
  languages text,
  fee_amount numeric(10,2),
  status text NOT NULL DEFAULT 'Pending',
  rejection_reason text,
  info_request text,
  doctor_code text NOT NULL DEFAULT substring(md5(random()::text) from 1 for 8),
  email_verified boolean NOT NULL DEFAULT false,
  rating numeric(3,2),
  applied_at timestamptz NOT NULL DEFAULT now(),
  reviewed_at timestamptz,
  reviewed_by text
);

CREATE TABLE IF NOT EXISTS parents (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  full_name text NOT NULL,
  email text NOT NULL UNIQUE,
  phone text,
  city text,
  auth_provider text NOT NULL DEFAULT 'Email',
  is_verified boolean NOT NULL DEFAULT false,
  status text NOT NULL DEFAULT 'Active',
  created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS children (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  parent_id uuid NOT NULL REFERENCES parents(id) ON DELETE CASCADE,
  name text NOT NULL,
  gender text,
  age_years int,
  streak_days int NOT NULL DEFAULT 0,
  status text NOT NULL DEFAULT 'Active',
  created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS therapist_links (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  therapist_id uuid NOT NULL REFERENCES therapists(id) ON DELETE CASCADE,
  child_id uuid NOT NULL REFERENCES children(id) ON DELETE CASCADE,
  status text NOT NULL DEFAULT 'Requested',
  requested_at timestamptz NOT NULL DEFAULT now(),
  note text
);

CREATE TABLE IF NOT EXISTS appointments (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  therapist_id uuid NOT NULL REFERENCES therapists(id) ON DELETE CASCADE,
  child_id uuid NOT NULL REFERENCES children(id) ON DELETE CASCADE,
  scheduled_at timestamptz NOT NULL,
  status text NOT NULL DEFAULT 'Scheduled',
  mode text NOT NULL DEFAULT 'Online',
  fee_amount numeric(10,2)
);

CREATE TABLE IF NOT EXISTS therapist_ratings (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  therapist_id uuid NOT NULL REFERENCES therapists(id) ON DELETE CASCADE,
  parent_id uuid NOT NULL REFERENCES parents(id) ON DELETE CASCADE,
  rating int NOT NULL CHECK (rating BETWEEN 1 AND 5),
  review text,
  is_hidden boolean NOT NULL DEFAULT false,
  created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS sounds (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  letter text NOT NULL,
  name_en text NOT NULL,
  name_ur text NOT NULL,
  ipa text,
  description text,
  sort_order int NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS content_items (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  sound_id uuid NOT NULL REFERENCES sounds(id) ON DELETE CASCADE,
  level int NOT NULL CHECK (level BETWEEN 1 AND 5),
  text_ur text NOT NULL,
  transliteration text,
  position_in_word text,
  audio_url text,
  expected_text text,
  validated_by_therapist boolean NOT NULL DEFAULT false,
  status text NOT NULL DEFAULT 'Draft',
  version int NOT NULL DEFAULT 1,
  created_at timestamptz NOT NULL DEFAULT now(),
  updated_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS content_reviews (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  content_item_id uuid NOT NULL REFERENCES content_items(id) ON DELETE CASCADE,
  reviewer text NOT NULL,
  action text NOT NULL,
  comment text,
  created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS practice_attempts (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  child_id uuid NOT NULL REFERENCES children(id) ON DELETE CASCADE,
  sound_id uuid NOT NULL REFERENCES sounds(id) ON DELETE CASCADE,
  content_item_id uuid REFERENCES content_items(id) ON DELETE SET NULL,
  level int NOT NULL,
  accuracy numeric(5,2) NOT NULL,
  passed boolean NOT NULL,
  created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS daily_tips (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  title_ur text NOT NULL,
  body_ur text NOT NULL,
  tip_date date,
  is_active boolean NOT NULL DEFAULT true,
  created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS announcements (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  title text NOT NULL,
  body text NOT NULL,
  audience text NOT NULL DEFAULT 'All',
  recipient_count int NOT NULL DEFAULT 0,
  sent_by text,
  sent_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS support_messages (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  parent_name text NOT NULL,
  parent_email text NOT NULL,
  subject text NOT NULL,
  message text NOT NULL,
  status text NOT NULL DEFAULT 'Open',
  assigned_to text,
  reply text,
  created_at timestamptz NOT NULL DEFAULT now(),
  resolved_at timestamptz
);

CREATE TABLE IF NOT EXISTS deletion_requests (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  parent_id uuid NOT NULL REFERENCES parents(id) ON DELETE CASCADE,
  reason text,
  status text NOT NULL DEFAULT 'Pending',
  requested_at timestamptz NOT NULL DEFAULT now(),
  processed_by text,
  processed_at timestamptz
);

CREATE TABLE IF NOT EXISTS audit_logs (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  admin_email text NOT NULL,
  action text NOT NULL,
  entity text NOT NULL,
  entity_id text,
  details text,
  created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS app_settings (
  key text PRIMARY KEY,
  value text NOT NULL,
  updated_at timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_children_parent ON children(parent_id);
CREATE INDEX IF NOT EXISTS idx_attempts_child ON practice_attempts(child_id);
CREATE INDEX IF NOT EXISTS idx_attempts_created ON practice_attempts(created_at);
CREATE INDEX IF NOT EXISTS idx_content_sound ON content_items(sound_id);
CREATE INDEX IF NOT EXISTS idx_links_therapist ON therapist_links(therapist_id);
CREATE INDEX IF NOT EXISTS idx_appts_therapist ON appointments(therapist_id);
CREATE INDEX IF NOT EXISTS idx_audit_created ON audit_logs(created_at);

ALTER TABLE admins ENABLE ROW LEVEL SECURITY;
ALTER TABLE therapists ENABLE ROW LEVEL SECURITY;
ALTER TABLE parents ENABLE ROW LEVEL SECURITY;
ALTER TABLE children ENABLE ROW LEVEL SECURITY;
ALTER TABLE therapist_links ENABLE ROW LEVEL SECURITY;
ALTER TABLE appointments ENABLE ROW LEVEL SECURITY;
ALTER TABLE therapist_ratings ENABLE ROW LEVEL SECURITY;
ALTER TABLE sounds ENABLE ROW LEVEL SECURITY;
ALTER TABLE content_items ENABLE ROW LEVEL SECURITY;
ALTER TABLE content_reviews ENABLE ROW LEVEL SECURITY;
ALTER TABLE practice_attempts ENABLE ROW LEVEL SECURITY;
ALTER TABLE daily_tips ENABLE ROW LEVEL SECURITY;
ALTER TABLE announcements ENABLE ROW LEVEL SECURITY;
ALTER TABLE support_messages ENABLE ROW LEVEL SECURITY;
ALTER TABLE deletion_requests ENABLE ROW LEVEL SECURITY;
ALTER TABLE audit_logs ENABLE ROW LEVEL SECURITY;
ALTER TABLE app_settings ENABLE ROW LEVEL SECURITY;

-- Admin-only data: no anon/authenticated policies on purpose (deny-by-default).
-- The ASP.NET admin panel and FastAPI backend connect with privileged server roles.
GRANT SELECT, INSERT, UPDATE, DELETE ON admins, therapists, parents, children,
  therapist_links, appointments, therapist_ratings, sounds, content_items,
  content_reviews, practice_attempts, daily_tips, announcements, support_messages,
  deletion_requests, audit_logs, app_settings TO service_role;
