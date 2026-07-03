-- Migration: 2026-07-01 — Superadmin approval workflow + 2-superadmin cap
-- Usage: run this in Supabase SQL editor or via psql against your DB.
-- Note: Seed the initial two superadmin accounts manually after creating corresponding auth.users rows.

BEGIN;

-- 1) Add approval-related columns to profiles (idempotent)
DO $$
BEGIN
  IF NOT EXISTS (
    SELECT 1 FROM information_schema.columns
    WHERE table_schema = 'public' AND table_name = 'profiles' AND column_name = 'requested_role') THEN
    ALTER TABLE public.profiles ADD COLUMN requested_role text NOT NULL DEFAULT 'inspector';
  END IF;

  IF NOT EXISTS (
    SELECT 1 FROM information_schema.columns
    WHERE table_schema = 'public' AND table_name = 'profiles' AND column_name = 'approval_status') THEN
    ALTER TABLE public.profiles ADD COLUMN approval_status text NOT NULL DEFAULT 'pending';
  END IF;

  IF NOT EXISTS (
    SELECT 1 FROM information_schema.columns
    WHERE table_schema = 'public' AND table_name = 'profiles' AND column_name = 'approved_by') THEN
    ALTER TABLE public.profiles ADD COLUMN approved_by uuid REFERENCES public.profiles(id);
  END IF;

  IF NOT EXISTS (
    SELECT 1 FROM information_schema.columns
    WHERE table_schema = 'public' AND table_name = 'profiles' AND column_name = 'approved_at') THEN
    ALTER TABLE public.profiles ADD COLUMN approved_at timestamptz;
  END IF;

  IF NOT EXISTS (
    SELECT 1 FROM information_schema.columns
    WHERE table_schema = 'public' AND table_name = 'profiles' AND column_name = 'rejected_by') THEN
    ALTER TABLE public.profiles ADD COLUMN rejected_by uuid REFERENCES public.profiles(id);
  END IF;

  IF NOT EXISTS (
    SELECT 1 FROM information_schema.columns
    WHERE table_schema = 'public' AND table_name = 'profiles' AND column_name = 'rejected_at') THEN
    ALTER TABLE public.profiles ADD COLUMN rejected_at timestamptz;
  END IF;

  IF NOT EXISTS (
    SELECT 1 FROM information_schema.columns
    WHERE table_schema = 'public' AND table_name = 'profiles' AND column_name = 'rejection_reason') THEN
    ALTER TABLE public.profiles ADD COLUMN rejection_reason text;
  END IF;
END$$;

-- (Optional) Ensure role domain includes 'superadmin'. If you already added it in schema file this will be a no-op.
DO $$
BEGIN
  -- set default role to 'inspector' if column exists and no default
  IF EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='profiles' AND column_name='role') THEN
    -- try to set default (harmless if already set)
    EXECUTE 'ALTER TABLE public.profiles ALTER COLUMN role SET DEFAULT ''inspector''';
  END IF;
END$$;

-- 2) Create/replace helper functions (idempotent)

CREATE OR REPLACE FUNCTION public.current_user_approval_status()
RETURNS text AS $$
  SELECT approval_status FROM public.profiles WHERE id = auth.uid();
$$ LANGUAGE sql SECURITY DEFINER STABLE;

CREATE OR REPLACE FUNCTION public.current_user_is_superadmin()
RETURNS boolean AS $$
  SELECT COALESCE((SELECT role FROM public.profiles WHERE id = auth.uid()) = 'superadmin', false);
$$ LANGUAGE sql SECURITY DEFINER STABLE;

CREATE OR REPLACE FUNCTION public.current_user_can_access()
RETURNS boolean AS $$
  SELECT COALESCE(public.current_user_is_superadmin() OR public.current_user_approval_status() = 'approved', false);
$$ LANGUAGE sql SECURITY DEFINER STABLE;

-- Trigger function: enforce only two superadmins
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

-- Trigger function: protect privilege fields from non-superadmins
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

-- RPC to approve a user account (to be called by superadmins)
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

-- RPC to reject a user account (to be called by superadmins)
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

-- 3) Create triggers (safe drop then create)
DROP TRIGGER IF EXISTS profiles_superadmin_limit ON public.profiles;
CREATE TRIGGER profiles_superadmin_limit
  BEFORE INSERT OR UPDATE ON public.profiles
  FOR EACH ROW EXECUTE FUNCTION public.enforce_superadmin_limit();

DROP TRIGGER IF EXISTS profiles_protect_privileges ON public.profiles;
CREATE TRIGGER profiles_protect_privileges
  BEFORE UPDATE ON public.profiles
  FOR EACH ROW EXECUTE FUNCTION public.protect_profile_privileges();

-- 4) Row-level security policy adjustments (drop and recreate)
-- Adjust policies to require approved users or superadmins, and restrict privileged actions to superadmins.

-- profiles policies
DROP POLICY IF EXISTS profiles_select ON public.profiles;
CREATE POLICY profiles_select ON public.profiles FOR SELECT
  USING (id = auth.uid() OR public.current_user_is_superadmin());

DROP POLICY IF EXISTS profiles_update_own ON public.profiles;
CREATE POLICY profiles_update_own ON public.profiles FOR UPDATE USING (id = auth.uid());

DROP POLICY IF EXISTS profiles_update_superadmin ON public.profiles;
CREATE POLICY profiles_update_superadmin ON public.profiles FOR UPDATE USING (public.current_user_is_superadmin());

-- projects
DROP POLICY IF EXISTS projects_select ON public.projects;
CREATE POLICY projects_select ON public.projects FOR SELECT USING (auth.uid() IS NOT NULL AND is_active = true AND public.current_user_can_access());

DROP POLICY IF EXISTS projects_admin ON public.projects;
CREATE POLICY projects_admin ON public.projects FOR ALL USING (public.current_user_is_superadmin());

-- ir_types
DROP POLICY IF EXISTS ir_types_select ON public.ir_types;
CREATE POLICY ir_types_select ON public.ir_types FOR SELECT USING (auth.uid() IS NOT NULL AND is_active = true AND public.current_user_can_access());

DROP POLICY IF EXISTS ir_types_admin ON public.ir_types;
CREATE POLICY ir_types_admin ON public.ir_types FOR ALL USING (public.current_user_is_superadmin());

-- villages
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

-- notification tokens left as "own"
DROP POLICY IF EXISTS notif_tokens_own ON public.notification_tokens;
CREATE POLICY notif_tokens_own ON public.notification_tokens FOR ALL USING (user_id = auth.uid());

COMMIT;

--
-- Bootstrap tip: after creating the migration, create two initial superadmins by
-- running (example):
--
-- UPDATE public.profiles SET role = 'superadmin', approval_status = 'approved', approved_by = '<existing-superadmin-uuid-or-null>', approved_at = now(), is_active = true WHERE id IN ('<user-uuid-1>','<user-uuid-2>');
--
-- Replace <user-uuid-1> and <user-uuid-2> with the auth.users UUIDs for the accounts
-- you want to promote. Do this once; the trigger will block a third superadmin.
