# Project memory

## Product intent & audience

- **SpeakEasy Admin Panel**: web-based admin site for an Urdu articulation speech-therapy system for children. Complements two Flutter apps (Parent, Therapist) backed by FastAPI on Vercel + Supabase (PostgreSQL).
- Audience: administrators only (roles: SuperAdmin, ContentReviewer, SupportAgent). Must not alter mobile-app behavior.
- Scope: therapist approvals, user/child management, Urdu content (5 levels: Words, Sentences, Fill in the Blanks, Poems, Story) with review/publish workflow, analytics, oversight (links/appointments/ratings), communication (tips, announcements, support inbox), deletion requests, audit log, settings. AI chatbot & in-app chat are "Coming soon" placeholders.

## Brand personality & voice

- Calm, clinical, trustworthy. Pakistani context: realistic names, Islamabad/Lahore/Karachi, fees in rupees, real Urdu letters/words.
- Professional admin tone; no emojis in UI (Bootstrap Icons, line icons only).

## Visual design & UX direction

- Bootstrap 5 + custom teal theme. Deep teal primary; sidebar/headings dark teal `#0F2A26`; tints `#E3F0ED`, `#CFE6E0`; page bg `#F4F6F6`; white cards; borders `#E2E8E7`; muted text `#5B6B68`.
- Status chips: green = Approved/Active/Published, amber = Pending/Draft, red = Rejected/Suspended, grey = Archived.
- Left grouped sidebar; top bar with search, notification bell (pending count), admin menu.
- Chart.js for charts; DataTables/server-side paging; Noto Nastaliq Urdu font, RTL, for Urdu text.
- Empty states, confirmation modals for destructive actions, toast messages. Responsive down to tablet.

## Decisions, constraints & rationale

- Stack: ASP.NET Core 8 MVC + Razor, layered (Controllers / Services / Models-ViewModels / Data), EF Core + Npgsql, cookie auth, roles via `[Authorize(Roles=...)]`, hidden menu items per role.
- **Supabase public schema was empty** — no pre-existing SpeakEasy tables. Admin panel defines/creates the schema itself (17 tables: admins, therapists, parents, children, links, appointments, ratings, sounds, content items, practice attempts, tips, announcements, support inbox, deletion requests, audit log, settings) via migrations; EF Core maps to these.
- Direct DB password not in local `.env` (only public URL + anon key); connection string read from `SUPABASE_DB_URL` env var or user-secrets. App degrades gracefully (no crash) when DB unreachable; startup seed-admin is fault-tolerant.
- FastAPI backend not yet confirmed available; a typed HttpClient service is scaffolded for business-logic actions (e.g., therapist approval notifications).
- Security: HTTPS only, anti-forgery on all forms, lockout after 5 failed logins, password hashing, secrets never in code, audit log entry per admin action.
- Project lives in `SpeakEasyAdmin/`; .NET 8 SDK (8.0.428) installed in environment.
- Demo-data mode seeded in Supabase: 7 therapists, 9 parents, 9 children, 10 sounds, 32 content items, 270 practice attempts over 30 days, plus appointments, reviews, support tickets, audit entries. Seeds use `ON CONFLICT` so re-runs are safe; keep seed SQL in small chunks (long tool inputs get mangled).
- App runs on port 5173 per launch settings (smoke tests must target that).

## Open questions & assumptions

- FastAPI backend endpoints for approval/notification flow are assumed/placeholder — actual routes unverified.
- Exact Supabase table naming may need alignment with any future mobile-app schema (apps currently have no tables to share).
- Build progress: all sidebar pages built — therapists (list, applications, approve/reject/request info, suspend, doctor code), parents & children (progress), deletion requests, sounds, content items (versioned), review & publish, scoring settings, analytics (practice, therapists, growth), links, appointments, ratings (hide/show), daily tips, notifications, support inbox, admin users, audit log (CSV export), system settings, global search. Demo data: supabase/seed_demo.sql. Remaining = README; FastAPI endpoints still unverified.