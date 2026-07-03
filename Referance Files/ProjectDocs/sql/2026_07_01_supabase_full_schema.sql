-- Full Supabase schema for Inspection Workflow Management System (v1.3)
-- Date: 2026-07-01
-- Run this single script in Supabase SQL editor (or psql) as a DB admin/service role.

BEGIN;

-- Ensure pgcrypto available for gen_random_uuid()
CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- ================================================================
-- 0. Shared trigger function: auto-update updated_at
-- ================================================================
CREATE OR REPLACE FUNCTION public.set_updated_at()
RETURNS TRIGGER AS $$
BEGIN
  NEW.updated_at = now();
  RETURN NEW;
END;
$$ LANGUAGE plpgsql;

-- ================================================================
-- 1. profiles (includes superadmin + approval fields)
-- ================================================================
CREATE TABLE IF NOT EXISTS public.profiles (
  id          uuid        PRIMARY KEY REFERENCES auth.users ON DELETE CASCADE,
  full_name   text        NOT NULL,
  email       text        NOT NULL UNIQUE,
  role        text        NOT NULL DEFAULT 'inspector'
                          CHECK (role IN ('superadmin', 'admin', 'inspector', 'viewer')),
  requested_role text     NOT NULL DEFAULT 'inspector'
                          CHECK (requested_role IN ('admin', 'inspector', 'viewer')),
  approval_status text    NOT NULL DEFAULT 'pending'
                          CHECK (approval_status IN ('pending', 'approved', 'rejected')),
  approved_by uuid        REFERENCES public.profiles(id),
  approved_at timestamptz,
  rejected_by uuid        REFERENCES public.profiles(id),
  rejected_at timestamptz,
  rejection_reason text,
  phone       text,
  is_active   boolean     NOT NULL DEFAULT true,
  created_at  timestamptz NOT NULL DEFAULT now(),
  updated_at  timestamptz NOT NULL DEFAULT now()
);

-- Trigger functions and helpers related to profiles
CREATE OR REPLACE FUNCTION public.current_user_role()
RETURNS text AS $$
  SELECT role FROM public.profiles WHERE id = auth.uid();
$$ LANGUAGE sql SECURITY DEFINER STABLE;

CREATE OR REPLACE FUNCTION public.current_user_approval_status()
RETURNS text AS $$
  SELECT approval_status FROM public.profiles WHERE id = auth.uid();
$$ LANGUAGE sql SECURITY DEFINER STABLE;

CREATE OR REPLACE FUNCTION public.current_user_is_superadmin()
RETURNS boolean AS $$
  SELECT COALESCE(public.current_user_role() = 'superadmin', false);
$$ LANGUAGE sql SECURITY DEFINER STABLE;

CREATE OR REPLACE FUNCTION public.current_user_can_access()
RETURNS boolean AS $$
  SELECT COALESCE(public.current_user_is_superadmin() OR public.current_user_approval_status() = 'approved', false);
$$ LANGUAGE sql SECURITY DEFINER STABLE;

-- enforce only two superadmins
CREATE OR REPLACE FUNCTION public.enforce_superadmin_limit()
RETURNS TRIGGER AS $$
DECLARE
  v_superadmin_count integer;
BEGIN
  IF NEW.role = 'superadmin' AND (TG_OP = 'INSERT' OR (TG_OP = 'UPDATE' AND COALESCE(OLD.role,'') <> 'superadmin')) THEN
    SELECT count(*) INTO v_superadmin_count FROM public.profiles WHERE role = 'superadmin' AND id <> COALESCE(OLD.id, NEW.id);
    IF v_superadmin_count >= 2 THEN
      RAISE EXCEPTION 'Only two superadmins are allowed';
    END IF;
  END IF;
  RETURN NEW;
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

-- protect privilege fields from non-superadmins
CREATE OR REPLACE FUNCTION public.protect_profile_privileges()
RETURNS TRIGGER AS $$
BEGIN
  IF public.current_user_is_superadmin() THEN
    RETURN NEW;
  END IF;

  IF TG_OP = 'UPDATE' THEN
    IF NEW.role IS DISTINCT FROM OLD.role
       OR NEW.requested_role IS DISTINCT FROM OLD.requested_role
       OR NEW.approval_status IS DISTINCT FROM OLD.approval_status
       OR NEW.approved_by IS DISTINCT FROM OLD.approved_by
       OR NEW.approved_at IS DISTINCT FROM OLD.approved_at
       OR NEW.rejected_by IS DISTINCT FROM OLD.rejected_by
       OR NEW.rejected_at IS DISTINCT FROM OLD.rejected_at
       OR NEW.rejection_reason IS DISTINCT FROM OLD.rejection_reason
       OR NEW.is_active IS DISTINCT FROM OLD.is_active THEN
      RAISE EXCEPTION 'Only superadmins can change role or approval fields';
    END IF;
  END IF;

  RETURN NEW;
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

-- RPCs to approve/reject accounts
CREATE OR REPLACE FUNCTION public.approve_user_account(p_user_id uuid, p_granted_role text)
RETURNS void AS $$
BEGIN
  IF NOT public.current_user_is_superadmin() THEN
    RAISE EXCEPTION 'Only superadmins can approve accounts';
  END IF;

  IF p_granted_role NOT IN ('admin', 'inspector', 'viewer') THEN
    RAISE EXCEPTION 'Invalid granted role';
  END IF;

  UPDATE public.profiles
     SET role = p_granted_role,
         approval_status = 'approved',
         approved_by = auth.uid(),
         approved_at = now(),
         rejected_by = NULL,
         rejected_at = NULL,
         rejection_reason = NULL,
         is_active = true
   WHERE id = p_user_id;
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

CREATE OR REPLACE FUNCTION public.reject_user_account(p_user_id uuid, p_reason text)
RETURNS void AS $$
BEGIN
  IF NOT public.current_user_is_superadmin() THEN
    RAISE EXCEPTION 'Only superadmins can reject accounts';
  END IF;

  UPDATE public.profiles
     SET approval_status = 'rejected',
         rejected_by = auth.uid(),
         rejected_at = now(),
         rejection_reason = p_reason,
         is_active = false
   WHERE id = p_user_id;
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

-- When auth.users row created, seed profiles row
CREATE OR REPLACE FUNCTION public.handle_new_user()
RETURNS TRIGGER AS $$
BEGIN
  INSERT INTO public.profiles (id, full_name, email, role, requested_role)
  VALUES (
    NEW.id,
    COALESCE(NEW.raw_user_meta_data->>'full_name', NEW.email),
    NEW.email,
    'inspector',
    COALESCE(NEW.raw_user_meta_data->>'requested_role', 'inspector')
  );
  RETURN NEW;
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

-- Triggers for profiles
DROP TRIGGER IF EXISTS profiles_superadmin_limit ON public.profiles;
CREATE TRIGGER profiles_superadmin_limit
  BEFORE INSERT OR UPDATE ON public.profiles
  FOR EACH ROW EXECUTE FUNCTION public.enforce_superadmin_limit();

DROP TRIGGER IF EXISTS profiles_protect_privileges ON public.profiles;
CREATE TRIGGER profiles_protect_privileges
  BEFORE UPDATE ON public.profiles
  FOR EACH ROW EXECUTE FUNCTION public.protect_profile_privileges();

DROP TRIGGER IF EXISTS profiles_updated_at ON public.profiles;
CREATE TRIGGER profiles_updated_at
  BEFORE UPDATE ON public.profiles
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

-- Hook to create profile when auth user created (Supabase provides auth.users)
DROP TRIGGER IF EXISTS on_auth_user_created ON auth.users;
CREATE TRIGGER on_auth_user_created
  AFTER INSERT ON auth.users
  FOR EACH ROW EXECUTE FUNCTION public.handle_new_user();

-- ================================================================
-- 2. projects
-- ================================================================
CREATE TABLE IF NOT EXISTS public.projects (
  id          uuid        PRIMARY KEY DEFAULT gen_random_uuid(),
  name        text        NOT NULL,
  client      text,
  consultant  text,
  contractor  text,
  location    text,
  is_active   boolean     NOT NULL DEFAULT true,
  created_by  uuid        REFERENCES public.profiles(id),
  created_at  timestamptz NOT NULL DEFAULT now()
);

-- ================================================================
-- 3. ir_types
-- ================================================================
CREATE TABLE IF NOT EXISTS public.ir_types (
  id             uuid        PRIMARY KEY DEFAULT gen_random_uuid(),
  name           text        NOT NULL,
  name_ar        text,
  prefix         text        NOT NULL UNIQUE,
  current_number integer     NOT NULL DEFAULT 0,
  is_active      boolean     NOT NULL DEFAULT true,
  created_at     timestamptz NOT NULL DEFAULT now()
);

INSERT INTO public.ir_types (id, name, name_ar, prefix)
SELECT gen_random_uuid(), v.name, v.name_ar, v.prefix
FROM (VALUES
  ('Cable Laying','مد الكابلات','CAB'),
  ('Transformer','محول','TR'),
  ('Jointing','وصلات','JNT'),
  ('Civil Works','أعمال مدنية','CIV')
) AS v(name, name_ar, prefix)
WHERE NOT EXISTS (SELECT 1 FROM public.ir_types WHERE prefix = v.prefix);

-- Atomic IR number generator
CREATE OR REPLACE FUNCTION public.get_next_ir_number(p_ir_type_id UUID)
RETURNS TEXT AS $$
DECLARE
  v_prefix TEXT;
  v_next   INTEGER;
BEGIN
  SELECT prefix, current_number + 1
    INTO v_prefix, v_next
    FROM public.ir_types WHERE id = p_ir_type_id FOR UPDATE;

  UPDATE public.ir_types SET current_number = v_next WHERE id = p_ir_type_id;

  RETURN v_prefix || '-' || LPAD(v_next::TEXT, 4, '0');
END;
$$ LANGUAGE plpgsql;

-- ================================================================
-- 4. villages
-- ================================================================
CREATE TABLE IF NOT EXISTS public.villages (
  id         serial      PRIMARY KEY,
  name       text        NOT NULL UNIQUE,
  created_at timestamptz NOT NULL DEFAULT now()
);

-- ================================================================
-- 5. inspection_requests
-- ================================================================
CREATE TABLE IF NOT EXISTS public.inspection_requests (
  id              uuid          PRIMARY KEY DEFAULT gen_random_uuid(),
  ir_number       text          UNIQUE,
  project_id      uuid          NOT NULL REFERENCES public.projects(id),
  ir_type_id      uuid          NOT NULL REFERENCES public.ir_types(id),
  village         text          NOT NULL,
  location        text          NOT NULL,
  chainage        text,
  route_name      text,
  drawing_number  text,
  cable_size      text,
  drum_number     text,
  quantity        numeric(10,2),
  quantity_unit   text,
  inspection_date date          NOT NULL,
  submitted_by    uuid          NOT NULL REFERENCES public.profiles(id),
  status          text          NOT NULL DEFAULT 'draft'
                                CHECK (status IN ('draft','pending_sync','submitted','generated','approved','rejected')),
  gps_latitude    double precision,
  gps_longitude   double precision,
  is_synced       boolean       NOT NULL DEFAULT false,
  notes           text,
  created_at      timestamptz   NOT NULL DEFAULT now(),
  updated_at      timestamptz   NOT NULL DEFAULT now(),
  deleted_at      timestamptz
);

CREATE INDEX IF NOT EXISTS idx_ir_status        ON public.inspection_requests(status);
CREATE INDEX IF NOT EXISTS idx_ir_submitted_by  ON public.inspection_requests(submitted_by);
CREATE INDEX IF NOT EXISTS idx_ir_project_id    ON public.inspection_requests(project_id);
CREATE INDEX IF NOT EXISTS idx_ir_ir_type_id    ON public.inspection_requests(ir_type_id);
CREATE INDEX IF NOT EXISTS idx_ir_created_at    ON public.inspection_requests(created_at DESC);

DROP TRIGGER IF EXISTS inspection_requests_updated_at ON public.inspection_requests;
CREATE TRIGGER inspection_requests_updated_at
  BEFORE UPDATE ON public.inspection_requests
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

-- ================================================================
-- 6. inspection_photos
-- ================================================================
CREATE TABLE IF NOT EXISTS public.inspection_photos (
  id                     uuid        PRIMARY KEY DEFAULT gen_random_uuid(),
  inspection_request_id  uuid        NOT NULL REFERENCES public.inspection_requests(id) ON DELETE CASCADE,
  photo_url              text        NOT NULL,
  storage_path           text        NOT NULL,
  local_uri              text,
  is_synced              boolean     NOT NULL DEFAULT false,
  uploaded_by            uuid        NOT NULL REFERENCES public.profiles(id),
  uploaded_at            timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_photos_request_id ON public.inspection_photos(inspection_request_id);

-- ================================================================
-- 7. generated_documents
-- ================================================================
-- ================================================================
-- 7. document_templates
-- ================================================================
CREATE TABLE IF NOT EXISTS public.document_templates (
  id           serial      PRIMARY KEY,
  name         text        NOT NULL,
  name_ar      text,
  description  text,
  ir_type_id   uuid        REFERENCES public.ir_types(id),
  storage_path text        NOT NULL,
  is_mock      boolean     NOT NULL DEFAULT false,
  is_active    boolean     NOT NULL DEFAULT true,
  created_by   uuid        REFERENCES public.profiles(id),
  created_at   timestamptz NOT NULL DEFAULT now()
);

INSERT INTO public.document_templates (name, name_ar, description, storage_path, is_mock, is_active)
SELECT v.name, v.name_ar, v.description, v.storage_path, v.is_mock, v.is_active
FROM (VALUES ('General Inspection Form (Mock)','نموذج الفحص العام (تجريبي)','Mock template derived from FORM.docx for development testing','templates/mock_general_inspection.docx', true, true))
  AS v(name, name_ar, description, storage_path, is_mock, is_active)
WHERE NOT EXISTS (SELECT 1 FROM public.document_templates WHERE storage_path = v.storage_path);

-- ================================================================
-- 8. generated_documents
-- ================================================================
CREATE TABLE IF NOT EXISTS public.generated_documents (
  id              bigserial   PRIMARY KEY,
  request_id      uuid        NOT NULL REFERENCES public.inspection_requests(id),
  template_id     integer     REFERENCES public.document_templates(id),
  generated_by    uuid        NOT NULL REFERENCES public.profiles(id),
  docx_path       text,
  pdf_path        text,
  docx_url        text,
  pdf_url         text,
  local_docx_path text,
  local_pdf_path  text,
  generated_at    timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_generated_documents_request_id ON public.generated_documents(request_id);

-- ================================================================
-- 9. export_log
-- ================================================================
CREATE TABLE IF NOT EXISTS public.export_log (
  id           bigserial   PRIMARY KEY,
  exported_by  uuid        NOT NULL REFERENCES public.profiles(id),
  export_type  text        NOT NULL,
  filters_json jsonb,
  row_count    integer,
  file_format  text        CHECK (file_format IN ('xlsx', 'csv')),
  exported_at  timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_export_log_exported_by ON public.export_log(exported_by);
CREATE INDEX IF NOT EXISTS idx_export_log_exported_at ON public.export_log(exported_at DESC);

-- ================================================================
-- 10. notification_tokens
-- ================================================================
CREATE TABLE IF NOT EXISTS public.notification_tokens (
  id                    bigserial   PRIMARY KEY,
  user_id               uuid        NOT NULL REFERENCES public.profiles(id) ON DELETE CASCADE,
  token                 text        NOT NULL UNIQUE,
  platform              text        NOT NULL CHECK (platform IN ('android','ios','windows')),
  notifications_enabled boolean     NOT NULL DEFAULT true,
  created_at            timestamptz NOT NULL DEFAULT now(),
  updated_at            timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_notification_tokens_user_id ON public.notification_tokens(user_id);

DROP TRIGGER IF EXISTS notification_tokens_updated_at ON public.notification_tokens;
CREATE TRIGGER notification_tokens_updated_at
  BEFORE UPDATE ON public.notification_tokens
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

-- ================================================================
-- 11. Row Level Security (RLS) Policies
-- ================================================================

ALTER TABLE public.profiles              ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.projects              ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.ir_types              ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.villages              ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.inspection_requests   ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.inspection_photos     ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.generated_documents   ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.document_templates    ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.export_log            ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.notification_tokens   ENABLE ROW LEVEL SECURITY;

-- profiles: own row + superadmins see all
DROP POLICY IF EXISTS profiles_select ON public.profiles;
CREATE POLICY profiles_select ON public.profiles FOR SELECT
  USING (id = auth.uid() OR public.current_user_is_superadmin());

DROP POLICY IF EXISTS profiles_update_own ON public.profiles;
CREATE POLICY profiles_update_own ON public.profiles FOR UPDATE USING (id = auth.uid());

DROP POLICY IF EXISTS profiles_update_superadmin ON public.profiles;
CREATE POLICY profiles_update_superadmin ON public.profiles FOR UPDATE USING (public.current_user_is_superadmin());

-- projects: approved users read; superadmin write
DROP POLICY IF EXISTS projects_select ON public.projects;
CREATE POLICY projects_select ON public.projects FOR SELECT USING (auth.uid() IS NOT NULL AND is_active = true AND public.current_user_can_access());

DROP POLICY IF EXISTS projects_admin ON public.projects;
CREATE POLICY projects_admin ON public.projects FOR ALL USING (public.current_user_is_superadmin());

-- ir_types: approved users read; superadmin write
DROP POLICY IF EXISTS ir_types_select ON public.ir_types;
CREATE POLICY ir_types_select ON public.ir_types FOR SELECT USING (auth.uid() IS NOT NULL AND is_active = true AND public.current_user_can_access());

DROP POLICY IF EXISTS ir_types_admin ON public.ir_types;
CREATE POLICY ir_types_admin ON public.ir_types FOR ALL USING (public.current_user_is_superadmin());

-- villages: approved users read
DROP POLICY IF EXISTS villages_read ON public.villages;
CREATE POLICY villages_read ON public.villages FOR SELECT USING (auth.uid() IS NOT NULL AND public.current_user_can_access());

-- inspection_requests
DROP POLICY IF EXISTS requests_select ON public.inspection_requests;
CREATE POLICY requests_select ON public.inspection_requests FOR SELECT
  USING (public.current_user_can_access() AND (submitted_by = auth.uid() OR public.current_user_role() IN ('superadmin', 'admin', 'viewer')));

DROP POLICY IF EXISTS requests_insert ON public.inspection_requests;
CREATE POLICY requests_insert ON public.inspection_requests FOR INSERT
  WITH CHECK (public.current_user_can_access() AND public.current_user_role() IN ('superadmin', 'admin', 'inspector') AND submitted_by = auth.uid());

DROP POLICY IF EXISTS requests_update ON public.inspection_requests;
CREATE POLICY requests_update ON public.inspection_requests FOR UPDATE
  USING (public.current_user_can_access() AND (public.current_user_role() IN ('superadmin', 'admin') OR (submitted_by = auth.uid() AND status IN ('draft', 'pending_sync'))));

-- inspection_photos
DROP POLICY IF EXISTS photos_select ON public.inspection_photos;
CREATE POLICY photos_select ON public.inspection_photos FOR SELECT
  USING (public.current_user_can_access() AND (uploaded_by = auth.uid() OR public.current_user_role() IN ('superadmin', 'admin', 'viewer')));

DROP POLICY IF EXISTS photos_insert ON public.inspection_photos;
CREATE POLICY photos_insert ON public.inspection_photos FOR INSERT WITH CHECK (uploaded_by = auth.uid());

-- generated_documents
DROP POLICY IF EXISTS docs_select ON public.generated_documents;
CREATE POLICY docs_select ON public.generated_documents FOR SELECT USING (public.current_user_can_access() AND public.current_user_role() IN ('superadmin', 'admin', 'viewer'));

DROP POLICY IF EXISTS docs_insert ON public.generated_documents;
CREATE POLICY docs_insert ON public.generated_documents FOR INSERT WITH CHECK (public.current_user_is_superadmin() OR public.current_user_role() = 'admin');

-- document_templates
DROP POLICY IF EXISTS templates_select ON public.document_templates;
CREATE POLICY templates_select ON public.document_templates FOR SELECT USING (auth.uid() IS NOT NULL AND is_active = true AND public.current_user_can_access());

DROP POLICY IF EXISTS templates_admin_all ON public.document_templates;
CREATE POLICY templates_admin_all ON public.document_templates FOR ALL USING (public.current_user_is_superadmin());

-- export_log
DROP POLICY IF EXISTS export_log_admin ON public.export_log;
CREATE POLICY export_log_admin ON public.export_log FOR ALL USING (public.current_user_is_superadmin());

-- notification_tokens left as "own"
DROP POLICY IF EXISTS notif_tokens_own ON public.notification_tokens;
CREATE POLICY notif_tokens_own ON public.notification_tokens FOR ALL USING (user_id = auth.uid());

COMMIT;

-- Bootstrap tip: after running the script, create two initial superadmins by
-- running (example):
--
-- UPDATE public.profiles SET role = 'superadmin', approval_status = 'approved', approved_by = NULL, approved_at = now(), is_active = true WHERE email IN ('kareem@example.com','khodry@example.com');
--
-- Or use UUIDs for more precision.
