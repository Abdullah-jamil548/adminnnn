-- SpeakEasy demo data for local testing of the admin panel.
-- Safe to re-run: rows are keyed on unique emails / fixed values and skipped if present.
-- Remove with: supabase/seed_demo_cleanup.sql

BEGIN;

-- ---------- Therapists ----------
INSERT INTO therapists (full_name, email, phone, city, qualification, specialization, license_number, languages, fee_amount, status, email_verified, rating, applied_at, reviewed_at, reviewed_by, rejection_reason)
VALUES
 ('Dr. Ayesha Siddiqui', 'ayesha.siddiqui@demo.speakeasy.pk', '0300-1234567', 'Lahore', 'MS Speech-Language Pathology (Riphah)', 'Articulation disorders', 'PSLP-2019-0412', 'Urdu, English, Punjabi', 3500, 'Approved', true, 4.70, now() - interval '200 days', now() - interval '198 days', 'admin@speakeasy.pk', NULL),
 ('Dr. Usman Raza', 'usman.raza@demo.speakeasy.pk', '0321-7654321', 'Islamabad', 'MPhil Speech Therapy (UHS)', 'Childhood apraxia of speech', 'PSLP-2017-0188', 'Urdu, English', 4000, 'Approved', true, 4.40, now() - interval '180 days', now() - interval '179 days', 'admin@speakeasy.pk', NULL),
 ('Sana Malik', 'sana.malik@demo.speakeasy.pk', '0333-2223344', 'Karachi', 'BS Speech & Language Therapy (Ziauddin)', 'Phonological disorders', 'PSLP-2021-0733', 'Urdu, Sindhi, English', 2500, 'Approved', true, 4.90, now() - interval '150 days', now() - interval '149 days', 'admin@speakeasy.pk', NULL),
 ('Bilal Ahmed', 'bilal.ahmed@demo.speakeasy.pk', '0345-9988776', 'Rawalpindi', 'MS Audiology & Speech (Riphah)', 'Stuttering & fluency', 'PSLP-2020-0560', 'Urdu, English', 3000, 'Approved', true, 4.10, now() - interval '120 days', now() - interval '118 days', 'admin@speakeasy.pk', NULL),
 ('Hina Javed', 'hina.javed@demo.speakeasy.pk', '0301-5556677', 'Faisalabad', 'BS Speech Therapy (GCU)', 'Articulation disorders', 'PSLP-2023-1021', 'Urdu, Punjabi', 2000, 'Pending', true, NULL, now() - interval '3 days', NULL, NULL, NULL),
 ('Kamran Shah', 'kamran.shah@demo.speakeasy.pk', '0312-4445566', 'Peshawar', 'MS Speech-Language Pathology (KMU)', 'Language delay', 'PSLP-2022-0915', 'Urdu, Pashto, English', 2800, 'Pending', false, NULL, now() - interval '1 day', NULL, NULL, NULL),
 ('Nadia Qureshi', 'nadia.qureshi@demo.speakeasy.pk', '0322-1112233', 'Multan', 'Diploma in Speech Therapy', 'General speech therapy', NULL, 'Urdu, Saraiki', 1500, 'Rejected', true, NULL, now() - interval '40 days', now() - interval '38 days', 'admin@speakeasy.pk', 'License number missing and qualification could not be verified.'),
 ('Faraz Hussain', 'faraz.hussain@demo.speakeasy.pk', '0300-8889990', 'Lahore', 'BS Speech & Language Therapy (UHS)', 'Articulation disorders', 'PSLP-2021-0802', 'Urdu, English', 2200, 'Suspended', true, 3.20, now() - interval '160 days', now() - interval '159 days', 'admin@speakeasy.pk', NULL)
ON CONFLICT (email) DO NOTHING;

-- ---------- Parents ----------
INSERT INTO parents (full_name, email, phone, city, auth_provider, is_verified, status, created_at)
VALUES
 ('Ahmed Khan', 'ahmed.khan@demo.speakeasy.pk', '0300-1112223', 'Lahore', 'Google', true, 'Active', now() - interval '300 days'),
 ('Fatima Noor', 'fatima.noor@demo.speakeasy.pk', '0321-2223334', 'Karachi', 'Email', true, 'Active', now() - interval '240 days'),
 ('Imran Ali', 'imran.ali@demo.speakeasy.pk', '0333-3334445', 'Islamabad', 'Phone', true, 'Active', now() - interval '200 days'),
 ('Saima Riaz', 'saima.riaz@demo.speakeasy.pk', '0345-4445556', 'Rawalpindi', 'Google', true, 'Active', now() - interval '150 days'),
 ('Tariq Mehmood', 'tariq.mehmood@demo.speakeasy.pk', '0301-5556667', 'Faisalabad', 'Email', false, 'Active', now() - interval '90 days'),
 ('Zainab Abbas', 'zainab.abbas@demo.speakeasy.pk', '0312-6667778', 'Lahore', 'Google', true, 'Active', now() - interval '60 days'),
 ('Owais Farooq', 'owais.farooq@demo.speakeasy.pk', '0322-7778889', 'Karachi', 'Phone', true, 'Active', now() - interval '25 days'),
 ('Rabia Aslam', 'rabia.aslam@demo.speakeasy.pk', '0300-8889991', 'Multan', 'Email', true, 'Suspended', now() - interval '110 days'),
 ('Hamza Yousaf', 'hamza.yousaf@demo.speakeasy.pk', '0321-9990001', 'Islamabad', 'Google', true, 'Active', now() - interval '8 days')
ON CONFLICT (email) DO NOTHING;

-- ---------- Children ----------
INSERT INTO children (parent_id, name, gender, age_years, streak_days, status, created_at)
SELECT p.id, c.name, c.gender, c.age, c.streak, 'Active', p.created_at + interval '1 day'
FROM (VALUES
  ('ahmed.khan@demo.speakeasy.pk', 'Ali', 'Male', 5, 12),
  ('ahmed.khan@demo.speakeasy.pk', 'Maryam', 'Female', 7, 3),
  ('fatima.noor@demo.speakeasy.pk', 'Hassan', 'Male', 6, 21),
  ('imran.ali@demo.speakeasy.pk', 'Aiza', 'Female', 4, 0),
  ('saima.riaz@demo.speakeasy.pk', 'Abdullah', 'Male', 8, 7),
  ('tariq.mehmood@demo.speakeasy.pk', 'Eman', 'Female', 5, 2),
  ('zainab.abbas@demo.speakeasy.pk', 'Musa', 'Male', 6, 15),
  ('owais.farooq@demo.speakeasy.pk', 'Hoorain', 'Female', 7, 4),
  ('rabia.aslam@demo.speakeasy.pk', 'Ibrahim', 'Male', 9, 0),
  ('hamza.yousaf@demo.speakeasy.pk', 'Zoya', 'Female', 5, 1)
) AS c(email, name, gender, age, streak)
JOIN parents p ON p.email = c.email
WHERE NOT EXISTS (SELECT 1 FROM children x WHERE x.parent_id = p.id AND x.name = c.name);

-- ---------- Sounds ----------
INSERT INTO sounds (letter, name_en, name_ur, ipa, description, sort_order)
SELECT * FROM (VALUES
  ('ر', 'Ray', 'رے', 'r', 'Tongue tip taps the ridge behind the upper teeth. Often replaced with ل or و.', 1),
  ('س', 'Seen', 'سین', 's', 'Air flows over the tongue through a narrow groove. Often lisped.', 2),
  ('ش', 'Sheen', 'شین', 'ʃ', 'Lips slightly rounded, tongue further back than س.', 3),
  ('ک', 'Kaaf', 'کاف', 'k', 'Back of the tongue touches the soft palate. Often fronted to ت.', 4),
  ('گ', 'Gaaf', 'گاف', 'ɡ', 'Voiced partner of ک.', 5),
  ('ل', 'Laam', 'لام', 'l', 'Tongue tip on the ridge, air flows around the sides.', 6),
  ('ج', 'Jeem', 'جیم', 'd͡ʒ', 'Voiced affricate; often replaced with ز or د.', 7),
  ('چ', 'Chay', 'چے', 't͡ʃ', 'Voiceless partner of ج.', 8),
  ('ق', 'Qaaf', 'قاف', 'q', 'Deep in the throat; often replaced with ک.', 9),
  ('ڑ', 'Rray', 'ڑے', 'ɽ', 'Retroflex flap; tongue curls back.', 10)
) AS v(letter, name_en, name_ur, ipa, description, sort_order)
WHERE NOT EXISTS (SELECT 1 FROM sounds s WHERE s.letter = v.letter);

-- ---------- Content items ----------
INSERT INTO content_items (sound_id, level, text_ur, transliteration, position_in_word, expected_text, validated_by_therapist, status, version, created_at, updated_at)
SELECT s.id, v.level, v.text_ur, v.translit, v.pos, v.text_ur, v.validated, v.status, 1, now() - interval '60 days', now() - (v.age || ' days')::interval
FROM (VALUES
  ('ر', 1, 'رسی', 'rassi', 'Initial', true, 'Published', 50),
  ('ر', 1, 'گاڑی', 'gaari', 'Medial', true, 'Published', 50),
  ('ر', 1, 'انار', 'anaar', 'Final', true, 'Published', 50),
  ('ر', 2, 'رانی روز روٹی کھاتی ہے۔', 'Rani roz roti khati hai.', NULL, true, 'Published', 40),
  ('ر', 3, 'میرے پاس ایک لال ___ ہے۔ (انار)', 'Mere paas aik laal ___ hai.', NULL, true, 'Published', 30),
  ('ر', 4, 'رم جھم رم جھم بارش آئی، ریت پہ رنگ برنگی چھائی', 'Rim jhim rim jhim baarish aayi', NULL, false, 'InReview', 2),
  ('ر', 5, 'ریحان روز صبح سویرے اٹھتا اور اپنی رنگین سائیکل پر اسکول جاتا تھا۔', 'Rehan roz subah savere uthta...', NULL, false, 'Draft', 5),
  ('س', 1, 'سیب', 'saib', 'Initial', true, 'Published', 45),
  ('س', 1, 'بستہ', 'basta', 'Medial', true, 'Published', 45),
  ('س', 1, 'گلاس', 'glaas', 'Final', true, 'Published', 45),
  ('س', 2, 'سارہ سات سیب لائی۔', 'Sara saat saib laayi.', NULL, true, 'Published', 35),
  ('س', 3, 'آسمان کا رنگ ___ ہے۔ (نیلا)', 'Aasmaan ka rang ___ hai.', NULL, false, 'InReview', 1),
  ('ش', 1, 'شیر', 'sher', 'Initial', true, 'Published', 44),
  ('ش', 1, 'بارش', 'baarish', 'Final', true, 'Published', 44),
  ('ش', 2, 'شیر شام کو شکار کرتا ہے۔', 'Sher shaam ko shikaar karta hai.', NULL, false, 'InReview', 3),
  ('ک', 1, 'کتاب', 'kitaab', 'Initial', true, 'Published', 42),
  ('ک', 1, 'مکان', 'makaan', 'Medial', true, 'Published', 42),
  ('ک', 2, 'کامران کالی کار چلاتا ہے۔', 'Kamran kaali car chalata hai.', NULL, true, 'Published', 30),
  ('گ', 1, 'گھر', 'ghar', 'Initial', true, 'Published', 41),
  ('گ', 1, 'آگ', 'aag', 'Final', false, 'Draft', 6),
  ('ل', 1, 'لڈو', 'laddu', 'Initial', true, 'Published', 40),
  ('ل', 1, 'پھول', 'phool', 'Final', true, 'Published', 40),
  ('ل', 4, 'لال لال پھول کھلے، لہرا کے سب سے ملے', 'Laal laal phool khile', NULL, true, 'Published', 20),
  ('ج', 1, 'جہاز', 'jahaaz', 'Initial', true, 'Published', 39),
  ('ج', 1, 'تاج', 'taaj', 'Final', true, 'Published', 39),
  ('چ', 1, 'چاند', 'chaand', 'Initial', true, 'Published', 38),
  ('چ', 1, 'چمچ', 'chamach', 'Final', false, 'Archived', 15),
  ('ق', 1, 'قلم', 'qalam', 'Initial', true, 'Published', 37),
  ('ق', 2, 'قاسم قلم سے لکھتا ہے۔', 'Qasim qalam se likhta hai.', NULL, false, 'Draft', 4),
  ('ڑ', 1, 'پہاڑ', 'pahaar', 'Final', true, 'Published', 36),
  ('ڑ', 1, 'گڑیا', 'guriya', 'Medial', true, 'Published', 36)
) AS v(letter, level, text_ur, translit, pos, validated, status, age)
JOIN sounds s ON s.letter = v.letter
WHERE NOT EXISTS (SELECT 1 FROM content_items c WHERE c.sound_id = s.id AND c.text_ur = v.text_ur);

-- ---------- Practice attempts (last 45 days) ----------
INSERT INTO practice_attempts (child_id, sound_id, content_item_id, level, accuracy, passed, created_at)
SELECT ch.id, ci.sound_id, ci.id, ci.level, acc, acc >= 70,
       now() - (d || ' days')::interval - (random() * interval '10 hours')
FROM children ch
JOIN parents p ON p.id = ch.parent_id AND p.email LIKE '%@demo.speakeasy.pk'
CROSS JOIN generate_series(0, 44) AS d
CROSS JOIN LATERAL (
  SELECT c.id, c.sound_id, c.level FROM content_items c
  WHERE c.status = 'Published' ORDER BY md5(ch.id::text || d::text || c.id::text) LIMIT 2
) ci
CROSS JOIN LATERAL (SELECT round((45 + random() * 53)::numeric, 2) AS acc) a
WHERE random() < 0.45 AND ch.name <> 'Aiza'
  AND NOT EXISTS (SELECT 1 FROM practice_attempts x WHERE x.child_id = ch.id);

-- ---------- Therapist links ----------
INSERT INTO therapist_links (therapist_id, child_id, status, requested_at, note)
SELECT t.id, ch.id, v.status, now() - (v.age || ' days')::interval, v.note
FROM (VALUES
  ('ayesha.siddiqui', 'Ali', 'Accepted', 90, NULL),
  ('ayesha.siddiqui', 'Musa', 'Accepted', 50, NULL),
  ('usman.raza', 'Hassan', 'Accepted', 120, NULL),
  ('usman.raza', 'Zoya', 'Requested', 2, NULL),
  ('sana.malik', 'Hoorain', 'Accepted', 20, NULL),
  ('sana.malik', 'Abdullah', 'Declined', 60, 'Therapist not accepting new patients'),
  ('bilal.ahmed', 'Abdullah', 'Accepted', 55, NULL),
  ('bilal.ahmed', 'Eman', 'Requested', 1, NULL),
  ('faraz.hussain', 'Maryam', 'Ended', 100, 'Parent ended the link')
) AS v(t, child, status, age, note)
JOIN therapists t ON t.email = v.t || '@demo.speakeasy.pk'
JOIN children ch ON ch.name = v.child
JOIN parents p ON p.id = ch.parent_id AND p.email LIKE '%@demo.speakeasy.pk'
WHERE NOT EXISTS (SELECT 1 FROM therapist_links x WHERE x.therapist_id = t.id AND x.child_id = ch.id);

-- ---------- Appointments (past 12 weeks + next 2 weeks) ----------
INSERT INTO appointments (therapist_id, child_id, scheduled_at, status, mode, fee_amount)
SELECT l.therapist_id, l.child_id,
       date_trunc('hour', now()) + (w * 7 || ' days')::interval + ((abs(hashtext(l.id::text)) % 5) || ' days')::interval + interval '10 hours',
       CASE WHEN w >= 0 THEN 'Scheduled'
            WHEN abs(hashtext(l.id::text || w::text)) % 10 = 0 THEN 'Cancelled'
            WHEN abs(hashtext(l.id::text || w::text)) % 10 = 1 THEN 'NoShow'
            ELSE 'Completed' END,
       CASE WHEN abs(hashtext(l.id::text || w::text)) % 3 = 0 THEN 'InPerson' ELSE 'Online' END,
       t.fee_amount
FROM therapist_links l
JOIN therapists t ON t.id = l.therapist_id AND t.email LIKE '%@demo.speakeasy.pk'
CROSS JOIN generate_series(-11, 1) AS w
WHERE l.status = 'Accepted'
  AND NOT EXISTS (SELECT 1 FROM appointments x WHERE x.therapist_id = l.therapist_id AND x.child_id = l.child_id);

-- ---------- Ratings ----------
INSERT INTO therapist_ratings (therapist_id, parent_id, rating, review, is_hidden, created_at)
SELECT t.id, p.id, v.rating, v.review, v.hidden, now() - (v.age || ' days')::interval
FROM (VALUES
  ('ayesha.siddiqui', 'ahmed.khan', 5, 'Ali ka ر ab bilkul saaf hai. Bohat shukriya Dr. Ayesha!', false, 20),
  ('ayesha.siddiqui', 'zainab.abbas', 4, 'Very patient with Musa. Sessions are well planned.', false, 10),
  ('usman.raza', 'fatima.noor', 4, 'Good progress in 3 months. Sometimes sessions start late.', false, 30),
  ('sana.malik', 'owais.farooq', 5, 'Excellent therapist, my daughter loves her sessions.', false, 5),
  ('bilal.ahmed', 'saima.riaz', 4, 'Helpful exercises for home practice.', false, 15),
  ('faraz.hussain', 'ahmed.khan', 1, 'Rude and unprofessional, call me on 0300-0000000 for details!!!', true, 95),
  ('faraz.hussain', 'tariq.mehmood', 3, 'Average experience.', false, 80)
) AS v(t, parent, rating, review, hidden, age)
JOIN therapists t ON t.email = v.t || '@demo.speakeasy.pk'
JOIN parents p ON p.email = v.parent || '@demo.speakeasy.pk'
WHERE NOT EXISTS (SELECT 1 FROM therapist_ratings x WHERE x.therapist_id = t.id AND x.parent_id = p.id);

-- ---------- Daily tips ----------
INSERT INTO daily_tips (title_ur, body_ur, tip_date, is_active)
SELECT * FROM (VALUES
  ('آئینے کے سامنے مشق', 'بچے کے ساتھ آئینے کے سامنے بیٹھ کر آوازیں نکالیں تاکہ وہ اپنی زبان اور ہونٹوں کو دیکھ سکے۔', current_date, true),
  ('روزانہ دس منٹ', 'لمبی مشق کے بجائے روزانہ دس منٹ کی مشق زیادہ فائدہ مند ہے۔', current_date + 1, true),
  ('تعریف کریں', 'ہر کوشش پر بچے کی تعریف کریں، چاہے آواز پوری طرح درست نہ ہو۔', current_date + 2, true),
  ('کہانی سنائیں', 'سونے سے پہلے کہانی سنائیں اور بچے سے مشکل الفاظ دہرانے کو کہیں۔', NULL, true),
  ('غلطی نہ دہرائیں', 'جب بچہ غلط بولے تو صرف درست لفظ آرام سے دہرا دیں، اسے ٹوکیں نہیں۔', NULL, false)
) AS v(title_ur, body_ur, tip_date, is_active)
WHERE NOT EXISTS (SELECT 1 FROM daily_tips d WHERE d.title_ur = v.title_ur);

-- ---------- Announcements ----------
INSERT INTO announcements (title, body, audience, recipient_count, sent_by, sent_at)
SELECT * FROM (VALUES
  ('نئی کہانیاں شامل', 'ر اور س کی آوازوں کے لیے نئی کہانیاں ایپ میں شامل کر دی گئی ہیں۔', 'Parents', 8, 'admin@speakeasy.pk', now() - interval '12 days'),
  ('Scheduled maintenance', 'The apps will be unavailable on Sunday from 2:00 to 3:00 AM PKT.', 'All', 12, 'admin@speakeasy.pk', now() - interval '4 days')
) AS v(title, body, audience, recipient_count, sent_by, sent_at)
WHERE NOT EXISTS (SELECT 1 FROM announcements a WHERE a.title = v.title);

-- ---------- Support messages ----------
INSERT INTO support_messages (parent_name, parent_email, subject, message, status, assigned_to, reply, created_at, resolved_at)
SELECT * FROM (VALUES
  ('Fatima Noor', 'fatima.noor@demo.speakeasy.pk', 'Recording does not start', 'Jab main mic ka button dabati hoon to recording start nahi hoti. Phone Samsung A14 hai.', 'Open', NULL, NULL, now() - interval '5 hours', NULL::timestamptz),
  ('Tariq Mehmood', 'tariq.mehmood@demo.speakeasy.pk', 'Verification email not received', 'I signed up 3 days ago but never got the verification email.', 'Open', NULL, NULL, now() - interval '1 day', NULL),
  ('Imran Ali', 'imran.ali@demo.speakeasy.pk', 'How to link a therapist?', 'Doctor code kahan daalna hai? Mujhe option nahi mil raha.', 'InProgress', 'admin@speakeasy.pk', NULL, now() - interval '2 days', NULL),
  ('Ahmed Khan', 'ahmed.khan@demo.speakeasy.pk', 'Score seems too strict', 'Ali says the word correctly but the app gives 55%.', 'Resolved', 'admin@speakeasy.pk', 'Thank you for reporting. We have adjusted the scoring for this word in the latest update.', now() - interval '10 days', now() - interval '8 days')
) AS v(parent_name, parent_email, subject, message, status, assigned_to, reply, created_at, resolved_at)
WHERE NOT EXISTS (SELECT 1 FROM support_messages s WHERE s.subject = v.subject AND s.parent_email = v.parent_email);

-- ---------- Deletion requests ----------
INSERT INTO deletion_requests (parent_id, reason, status, requested_at)
SELECT p.id, 'We moved abroad and no longer use the app. Please delete all our data.', 'Pending', now() - interval '2 days'
FROM parents p WHERE p.email = 'rabia.aslam@demo.speakeasy.pk'
  AND NOT EXISTS (SELECT 1 FROM deletion_requests d WHERE d.parent_id = p.id);

-- ---------- Audit history ----------
INSERT INTO audit_logs (admin_email, action, entity, entity_id, details, created_at)
SELECT 'admin@speakeasy.pk', v.action, v.entity, NULL, v.details, now() - (v.age || ' hours')::interval
FROM (VALUES
  ('Approved therapist', 'Therapist', 'Sana Malik', 3600),
  ('Rejected therapist', 'Therapist', 'Nadia Qureshi: License number missing', 912),
  ('Suspended therapist', 'Therapist', 'Faraz Hussain', 600),
  ('Published content', 'ContentItem', 'لال لال پھول کھلے (v1)', 480),
  ('Hid review', 'TherapistRating', '1★ for Faraz Hussain', 300),
  ('Sent announcement', 'Announcement', 'Scheduled maintenance → All (12)', 96)
) AS v(action, entity, details, age)
WHERE NOT EXISTS (SELECT 1 FROM audit_logs a WHERE a.action = v.action AND a.details = v.details);

COMMIT;
