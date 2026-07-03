-- Seed script: Egyptian village/project/user template data for WorkFlowApp
-- Date: 2026-07-03
-- Run in the Supabase SQL Editor (as postgres / service role — this bypasses RLS by design).
--
-- What this does:
--   1. Creates 4 demo auth users (1 superadmin, 1 admin, 2 inspectors) with matching
--      public.profiles rows, pre-approved so they're usable immediately.
--   2. Seeds public.villages with a list of real Upper/Lower Egypt village names.
--   3. Seeds public.projects with 3 sample cable-laying/electrification projects
--      (mirroring the "Hayah Karima" national rural-development scheme seen in
--      Referance Files/PDF_Output/DOC_5.pdf).
--   4. Seeds public.inspection_requests with ~12 sample IRs across villages/projects,
--      matching the fields on FORM.docx (chainage, cable_size, drum_number, etc.)
--   5. Skips public.ir_types / public.document_templates — already seeded by
--      2026_07_01_supabase_full_schema.sql.
--
-- Demo login password for all 4 seeded users: Passw0rd!123
-- (bcrypt hash below is for this password; change it if you want a different one)
--
-- NOTE — superadmin cap: the system allows a max of 2 superadmin accounts
-- (profiles_superadmin_limit trigger). This script creates ONE demo superadmin
-- (superadmin.demo@workflowapp.local). If you also run
-- 2026_07_03_add_second_superadmin.sql for moe.khodry@gmail.com, that will be
-- the 2nd and last one — run this seed script first, or drop the demo
-- superadmin afterwards if you want moe.khodry@gmail.com to be the primary.

BEGIN;

-- ================================================================
-- 1. Demo users (auth.users + public.profiles)
-- ================================================================

-- The profiles_protect_privileges trigger blocks role/approval_status changes
-- unless auth.uid() resolves to an existing superadmin. In the SQL Editor
-- (running as postgres/service_role) auth.uid() is NULL, so we temporarily
-- disable this one trigger for the duration of the seed transaction.
ALTER TABLE public.profiles DISABLE TRIGGER profiles_protect_privileges;

DO $$
DECLARE
  v_password_hash text := crypt('Passw0rd!123', gen_salt('bf'));
  v_superadmin_id uuid := 'a1111111-1111-4111-8111-111111111111';
  v_admin_id      uuid := 'a2222222-2222-4222-8222-222222222222';
  v_inspector1_id uuid := 'a3333333-3333-4333-8333-333333333333';
  v_inspector2_id uuid := 'a4444444-4444-4444-8444-444444444444';
BEGIN
  -- pgcrypto is already enabled by the base schema script (needed for crypt/gen_salt too)

  INSERT INTO auth.users (
    id, instance_id, aud, role, email, encrypted_password,
    email_confirmed_at, raw_app_meta_data, raw_user_meta_data,
    created_at, updated_at, confirmation_token, recovery_token,
    email_change_token_new, email_change
  ) VALUES
    (v_superadmin_id, '00000000-0000-0000-0000-000000000000', 'authenticated', 'authenticated',
     'superadmin.demo@workflowapp.local', v_password_hash, now(),
     '{"provider":"email","providers":["email"]}', '{"full_name":"Kareem Abdel Wahab"}',
     now(), now(), '', '', '', ''),
    (v_admin_id, '00000000-0000-0000-0000-000000000000', 'authenticated', 'authenticated',
     'admin.demo@workflowapp.local', v_password_hash, now(),
     '{"provider":"email","providers":["email"]}', '{"full_name":"Mostafa El Sayed"}',
     now(), now(), '', '', '', ''),
    (v_inspector1_id, '00000000-0000-0000-0000-000000000000', 'authenticated', 'authenticated',
     'inspector1.demo@workflowapp.local', v_password_hash, now(),
     '{"provider":"email","providers":["email"]}', '{"full_name":"Khodary Ahmed"}',
     now(), now(), '', '', '', ''),
    (v_inspector2_id, '00000000-0000-0000-0000-000000000000', 'authenticated', 'authenticated',
     'inspector2.demo@workflowapp.local', v_password_hash, now(),
     '{"provider":"email","providers":["email"]}', '{"full_name":"Mona Farouk"}',
     now(), now(), '', '', '', '')
  ON CONFLICT (id) DO NOTHING;

  -- matching identities rows (Supabase requires these for the user to be a valid email-identity account)
  INSERT INTO auth.identities (
    id, provider_id, user_id, identity_data, provider, last_sign_in_at, created_at, updated_at
  ) VALUES
    (gen_random_uuid(), v_superadmin_id::text, v_superadmin_id,
     jsonb_build_object('sub', v_superadmin_id::text, 'email', 'superadmin.demo@workflowapp.local'),
     'email', now(), now(), now()),
    (gen_random_uuid(), v_admin_id::text, v_admin_id,
     jsonb_build_object('sub', v_admin_id::text, 'email', 'admin.demo@workflowapp.local'),
     'email', now(), now(), now()),
    (gen_random_uuid(), v_inspector1_id::text, v_inspector1_id,
     jsonb_build_object('sub', v_inspector1_id::text, 'email', 'inspector1.demo@workflowapp.local'),
     'email', now(), now(), now()),
    (gen_random_uuid(), v_inspector2_id::text, v_inspector2_id,
     jsonb_build_object('sub', v_inspector2_id::text, 'email', 'inspector2.demo@workflowapp.local'),
     'email', now(), now(), now())
  ON CONFLICT DO NOTHING;

  -- handle_new_user() trigger already inserted default 'inspector'/pending profiles rows;
  -- promote/approve them here.
  UPDATE public.profiles SET
    role = 'superadmin', requested_role = 'admin', approval_status = 'approved',
    approved_at = now(), is_active = true, full_name = 'Kareem Abdel Wahab'
  WHERE id = v_superadmin_id;

  UPDATE public.profiles SET
    role = 'admin', requested_role = 'admin', approval_status = 'approved',
    approved_by = v_superadmin_id, approved_at = now(), is_active = true,
    full_name = 'Mostafa El Sayed'
  WHERE id = v_admin_id;

  UPDATE public.profiles SET
    role = 'inspector', requested_role = 'inspector', approval_status = 'approved',
    approved_by = v_superadmin_id, approved_at = now(), is_active = true,
    full_name = 'Khodary Ahmed'
  WHERE id = v_inspector1_id;

  UPDATE public.profiles SET
    role = 'inspector', requested_role = 'inspector', approval_status = 'approved',
    approved_by = v_superadmin_id, approved_at = now(), is_active = true,
    full_name = 'Mona Farouk'
  WHERE id = v_inspector2_id;
END $$;

ALTER TABLE public.profiles ENABLE TRIGGER profiles_protect_privileges;

-- ================================================================
-- 2. Villages (Egyptian villages — mix of Upper & Lower Egypt,
--    matching the "Hayah Karima" (Decent Life) rural development program)
-- ================================================================

INSERT INTO public.villages (name)
SELECT v.name FROM (VALUES
  ('دابود'),          -- Dabod, Aswan
  ('النوبة الجديدة'),  -- New Nubia, Aswan
  ('كوم أمبو'),        -- Kom Ombo, Aswan
  ('إدفو'),            -- Edfu, Aswan
  ('إسنا'),            -- Esna, Luxor
  ('طهطا'),            -- Tahta, Sohag
  ('جرجا'),            -- Girga, Sohag
  ('أخميم'),           -- Akhmim, Sohag
  ('ديروط'),           -- Deirout, Assiut
  ('منفلوط'),          -- Manfalut, Assiut
  ('ساقلتة'),          -- Saqulta, Assiut
  ('ببا'),             -- Beba, Beni Suef
  ('الفشن'),           -- El Fashn, Beni Suef
  ('سنورس'),           -- Sennuris, Fayoum
  ('إطسا'),            -- Etsa, Fayoum
  ('أشمون'),           -- Ashmoun, Monufia
  ('قويسنا'),          -- Quesna, Monufia
  ('ميت غمر'),         -- Mit Ghamr, Dakahlia
  ('طلخا'),            -- Talkha, Dakahlia
  ('كفر الشيخ')        -- Kafr El Sheikh
) AS v(name)
ON CONFLICT (name) DO NOTHING;

-- ================================================================
-- 3. Projects (rural electrification / cable-laying, matching DOC_5.pdf)
-- ================================================================

INSERT INTO public.projects (name, client, consultant, contractor, location, is_active, created_by)
SELECT v.name, v.client, v.consultant, v.contractor, v.location, true,
       (SELECT id FROM public.profiles WHERE email = 'superadmin.demo@workflowapp.local')
FROM (VALUES
  ('Hayah Karima – Aswan Governorate',
   'الجهاز المركزي للتعمير',
   'الشركة المصرية لنظم القوى الكهربائية (بجيسكو)',
   'الشركة السويدي للكابلات',
   'Aswan, Egypt'),
  ('Hayah Karima – Sohag Governorate',
   'الجهاز المركزي للتعمير',
   'الشركة المصرية لنظم القوى الكهربائية (بجيسكو)',
   'الشركة السويدي للكابلات',
   'Sohag, Egypt'),
  ('Hayah Karima – Fayoum Governorate',
   'الجهاز المركزي للتعمير',
   'الشركة المصرية لنظم القوى الكهربائية (بجيسكو)',
   'المقاولون العرب',
   'Fayoum, Egypt')
) AS v(name, client, consultant, contractor, location)
WHERE NOT EXISTS (SELECT 1 FROM public.projects WHERE name = v.name);

-- ================================================================
-- 4. Inspection Requests (sample IRs across the seeded villages/projects)
-- ================================================================

INSERT INTO public.inspection_requests (
  project_id, ir_type_id, village, location, chainage, route_name,
  drawing_number, cable_size, drum_number, quantity, quantity_unit,
  inspection_date, submitted_by, status, notes
)
SELECT
  p.id,
  t.id,
  d.village,
  d.location,
  d.chainage,
  d.route_name,
  d.drawing_number,
  d.cable_size,
  d.drum_number,
  d.quantity,
  d.quantity_unit,
  d.inspection_date,
  ins.id,
  d.status,
  d.notes
FROM (VALUES
  ('Hayah Karima – Aswan Governorate', 'Cable Laying', 'دابود',   'محول كسار بمحول وحدة التضامن', 'CH 0+480', 'دابود - الخط الرئيسي', 'DWG-CAB-101', '3x240 mm² XLPE', 'Drum-12', 480.00, 'm', DATE '2026-06-25', 'inspector1.demo@workflowapp.local', 'submitted', 'حفر مسار الكابل وتمديد الكابل تم بنجاح'),
  ('Hayah Karima – Aswan Governorate', 'Cable Laying', 'النوبة الجديدة', 'خط تغذية محول رقم 3', 'CH 1+120', 'طريق النوبة الجديدة', 'DWG-CAB-102', '3x185 mm² XLPE', 'Drum-15', 620.00, 'm', DATE '2026-06-27', 'inspector1.demo@workflowapp.local', 'submitted', NULL),
  ('Hayah Karima – Aswan Governorate', 'Transformer', 'كوم أمبو', 'محطة تحويل كوم أمبو الفرعية', 'CH 2+000', NULL, 'DWG-TR-045', NULL, NULL, 1.00, 'pcs', DATE '2026-06-20', 'inspector2.demo@workflowapp.local', 'generated', 'تركيب محول 500 ك.ف.أ'),
  ('Hayah Karima – Aswan Governorate', 'Jointing', 'إدفو', 'وصلة كابل جهد متوسط عند تقاطع الطريق الزراعي', 'CH 0+950', 'طريق إدفو الزراعي', 'DWG-JNT-018', '3x240 mm² XLPE', 'Drum-09', 2.00, 'pcs', DATE '2026-06-18', 'inspector2.demo@workflowapp.local', 'submitted', NULL),
  ('Hayah Karima – Aswan Governorate', 'Civil Works', 'إسنا', 'حفر وردم مسار الكابل الرئيسي', 'CH 0+000 - 1+500', 'طريق إسنا العام', 'DWG-CIV-007', NULL, NULL, 1500.00, 'm', DATE '2026-06-15', 'inspector1.demo@workflowapp.local', 'generated', 'تم الردم النهائي للمسار'),
  ('Hayah Karima – Sohag Governorate', 'Cable Laying', 'طهطا', 'محول كسار وحدة سكنية جديدة', 'CH 0+300', 'طهطا - شارع المحطة', 'DWG-CAB-201', '3x240 mm² XLPE', 'Drum-21', 300.00, 'm', DATE '2026-06-22', 'inspector2.demo@workflowapp.local', 'draft', NULL),
  ('Hayah Karima – Sohag Governorate', 'Cable Laying', 'جرجا', 'مد كابل جهد متوسط لتغذية المدرسة', 'CH 1+800', 'جرجا - طريق المدارس', 'DWG-CAB-202', '3x185 mm² XLPE', 'Drum-22', 800.00, 'm', DATE '2026-06-24', 'inspector1.demo@workflowapp.local', 'pending_sync', NULL),
  ('Hayah Karima – Sohag Governorate', 'Transformer', 'أخميم', 'محول توزيع رقم 7', 'CH 3+100', NULL, 'DWG-TR-051', NULL, NULL, 1.00, 'pcs', DATE '2026-06-19', 'inspector2.demo@workflowapp.local', 'submitted', 'فحص التأريض والتوصيلات'),
  ('Hayah Karima – Fayoum Governorate', 'Cable Laying', 'سنورس', 'مد كابل رئيسي لتغذية المركز', 'CH 0+600', 'سنورس - الطريق الرئيسي', 'DWG-CAB-301', '3x240 mm² XLPE', 'Drum-30', 600.00, 'm', DATE '2026-06-28', 'inspector1.demo@workflowapp.local', 'submitted', NULL),
  ('Hayah Karima – Fayoum Governorate', 'Jointing', 'إطسا', 'وصلة كابل عند نقطة تفرع', 'CH 1+050', NULL, 'DWG-JNT-025', '3x185 mm² XLPE', 'Drum-31', 3.00, 'pcs', DATE '2026-06-26', 'inspector2.demo@workflowapp.local', 'draft', NULL),
  ('Hayah Karima – Fayoum Governorate', 'Civil Works', 'إطسا', 'حفر مسار كابل بجوار الطريق الزراعي', 'CH 1+050 - 1+650', 'إطسا - الطريق الزراعي', 'DWG-CIV-014', NULL, NULL, 600.00, 'm', DATE '2026-06-29', 'inspector1.demo@workflowapp.local', 'pending_sync', 'يحتاج تصريح عبور طريق'),
  ('Hayah Karima – Fayoum Governorate', 'Cable Laying', 'سنورس', 'تمديد كابل احتياطي', 'CH 0+600 - 0+900', 'سنورس - الطريق الرئيسي', 'DWG-CAB-302', '3x240 mm² XLPE', 'Drum-32', 300.00, 'm', DATE '2026-07-01', 'inspector2.demo@workflowapp.local', 'draft', NULL)
) AS d(project_name, ir_type_name, village, location, chainage, route_name, drawing_number, cable_size, drum_number, quantity, quantity_unit, inspection_date, submitted_by_email, status, notes)
JOIN public.projects p ON p.name = d.project_name
JOIN public.ir_types t ON t.name = d.ir_type_name
JOIN public.profiles ins ON ins.email = d.submitted_by_email;

COMMIT;

-- ================================================================
-- Demo credentials (all 4 accounts share this password)
-- ================================================================
-- superadmin.demo@workflowapp.local  / Passw0rd!123   (superadmin)
-- admin.demo@workflowapp.local       / Passw0rd!123   (admin)
-- inspector1.demo@workflowapp.local  / Passw0rd!123   (inspector — Khodary Ahmed)
-- inspector2.demo@workflowapp.local  / Passw0rd!123   (inspector — Mona Farouk)
