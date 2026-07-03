# Database Schema — Inspection Workflow Management System

> **Backend**: Supabase (PostgreSQL)
> **Version**: 1.3
> **Date**: 2026-07-01 (updated — added superadmin approval flow and 2-superadmin cap)

---

## Entity Relationship Diagram

```
auth.users (Supabase managed)
    │
    │ 1:1
    ▼
profiles
    │
    │ 1:N                    1:N
    ▼                         ▼
inspection_requests ──── 1:N ──► generated_documents
    │         │                         │
    │ N:1     │ N:1                     │ N:1
    ▼         ▼                         ▼
projects   ir_types             document_templates
              (prefix + atomic counter)

inspection_requests ──── 1:N ──► inspection_photos

export_log           (audit trail of every export run)
notification_tokens  (FCM / APNs device tokens per user)
```

---

## IR Status Lifecycle

```
[Mobile — offline]    draft ──► pending_sync
                                     │
[Supabase — on sync]                 ▼
                               submitted
                                     │
[Desktop — Admin]                    ▼
                               generated
                                     │
[Future — Phase 2]                   ▼
                          approved / rejected
```

| Status | Set By | Meaning |
|--------|--------|---------|
| `draft` | Mobile (offline) | Created locally, not yet synced |
| `pending_sync` | Mobile (offline queue) | Queued for upload when connectivity returns |
| `submitted` | Supabase (on sync) | Successfully uploaded to cloud |
| `generated` | Desktop Admin | Word + PDF generated and saved |
| `approved` | Manager (Phase 2) | Manager reviewed and approved |
| `rejected` | Manager (Phase 2) | Manager rejected; engineer must revise |

## User Onboarding / Role Approval

- Signup creates a pending profile with a user-chosen `requested_role`.
- Only `superadmin` accounts can approve or reject users.
- The system supports a maximum of 2 active `superadmin` accounts.
- Approved users receive their granted `role`; rejected users remain inactive until manually reviewed again.
- Bootstrap the initial 2 `superadmin` accounts manually or through seed data.

---

## Tables

### `profiles`
Extends Supabase Auth users with application-specific data, requested roles, and approval state.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| `id` | `uuid` | `PRIMARY KEY`, `REFERENCES auth.users ON DELETE CASCADE` | Matches the Supabase Auth user UUID |
| `full_name` | `text` | `NOT NULL` | Display name shown on generated documents |
| `email` | `text` | `NOT NULL UNIQUE` | Login email address |
| `role` | `text` | `NOT NULL DEFAULT 'inspector'`, `CHECK (role IN ('superadmin','admin','inspector','viewer'))` | Granted application role |
| `requested_role` | `text` | `NOT NULL DEFAULT 'inspector'`, `CHECK (requested_role IN ('admin','inspector','viewer'))` | Role selected during signup and reviewed by a superadmin |
| `approval_status` | `text` | `NOT NULL DEFAULT 'pending'`, `CHECK (approval_status IN ('pending','approved','rejected'))` | Signup review status |
| `approved_by` | `uuid` | `REFERENCES profiles(id)` | Superadmin who approved the account |
| `approved_at` | `timestamptz` | | Approval timestamp |
| `rejected_by` | `uuid` | `REFERENCES profiles(id)` | Superadmin who rejected the account |
| `rejected_at` | `timestamptz` | | Rejection timestamp |
| `rejection_reason` | `text` | | Optional rejection reason shown to the user |
| `phone` | `text` | | Optional contact number |
| `is_active` | `boolean` | `NOT NULL DEFAULT true` | Whether the account is enabled |
| `created_at` | `timestamptz` | `NOT NULL DEFAULT now()` | Account creation timestamp |
| `updated_at` | `timestamptz` | `NOT NULL DEFAULT now()` | Last profile update timestamp |

---

### `projects`
Master list of construction/inspection projects. Every IR belongs to a project.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| `id` | `uuid` | `PRIMARY KEY DEFAULT gen_random_uuid()` | Unique project identifier |
| `name` | `text` | `NOT NULL` | Human-readable project name |
| `client` | `text` | | Client / owner organization |
| `consultant` | `text` | | Consulting engineer name |
| `contractor` | `text` | | Main contractor name |
| `location` | `text` | | Project site address or description |
| `is_active` | `boolean` | `NOT NULL DEFAULT true` | Soft-delete / archive flag |
| `created_by` | `uuid` | `REFERENCES profiles(id)` | Admin who created the project |
| `created_at` | `timestamptz` | `NOT NULL DEFAULT now()` | Creation timestamp |

---

### `ir_types`
Registry of IR categories. Each type has a unique prefix and an atomic counter used for IR number generation. Replaces the old flat `work_types` lookup table.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| `id` | `uuid` | `PRIMARY KEY DEFAULT gen_random_uuid()` | Unique IR type identifier |
| `name` | `text` | `NOT NULL` | Descriptive name e.g. `Cable Laying` |
| `name_ar` | `text` | | Arabic name |
| `prefix` | `text` | `NOT NULL UNIQUE` | Short prefix for IR numbers e.g. `CAB` |
| `current_number` | `integer` | `NOT NULL DEFAULT 0` | Atomic counter — incremented by RPC, never directly |
| `is_active` | `boolean` | `NOT NULL DEFAULT true` | Soft-delete flag |
| `created_at` | `timestamptz` | `NOT NULL DEFAULT now()` | Creation timestamp |

---

### `villages`
Lookup table for village names to ensure consistent naming.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| `id` | `serial` | `PRIMARY KEY` | Auto-incremented ID |
| `name` | `text` | `NOT NULL UNIQUE` | Village name (Arabic) |
| `created_at` | `timestamptz` | `NOT NULL DEFAULT now()` | Creation timestamp |

---

### `inspection_requests`
Core table. One row per Inspection Request. `ir_number` is `NULL` for offline/draft records and assigned atomically on sync via the `get_next_ir_number()` RPC.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| `id` | `uuid` | `PRIMARY KEY DEFAULT gen_random_uuid()` | Unique IR record identifier |
| `ir_number` | `text` | `UNIQUE, NULLABLE` | Assigned on sync e.g. `CAB-0042`; NULL while draft/offline |
| `project_id` | `uuid` | `NOT NULL REFERENCES projects(id)` | Associated project |
| `ir_type_id` | `uuid` | `NOT NULL REFERENCES ir_types(id)` | IR category and prefix source |
| `village` | `text` | `NOT NULL` | Village name (from `villages` lookup) |
| `location` | `text` | `NOT NULL` | Textual description of inspection location |
| `chainage` | `text` | | Chainage or station reference e.g. `CH 1+250` |
| `route_name` | `text` | | Road/route identifier |
| `drawing_number` | `text` | | Relevant drawing or document reference |
| `cable_size` | `text` | | Cable specification e.g. `3×185mm² XLPE` |
| `drum_number` | `text` | | Cable drum or reel identifier |
| `quantity` | `numeric(10,2)` | | Quantity of material inspected |
| `quantity_unit` | `text` | | Unit of measure e.g. `m`, `kg`, `pcs` |
| `inspection_date` | `date` | `NOT NULL` | Date the inspection is scheduled or occurred |
| `submitted_by` | `uuid` | `NOT NULL REFERENCES profiles(id)` | FK to the inspector who submitted |
| `status` | `text` | `NOT NULL DEFAULT 'draft'`, `CHECK (status IN ('draft','pending_sync','submitted','generated','approved','rejected'))` | Current lifecycle status |
| `gps_latitude` | `double precision` | | GPS coordinate at capture time |
| `gps_longitude` | `double precision` | | GPS coordinate at capture time |
| `is_synced` | `boolean` | `NOT NULL DEFAULT false` | Sync flag for offline reconciliation |
| `notes` | `text` | | Optional free-text notes / remarks |
| `created_at` | `timestamptz` | `NOT NULL DEFAULT now()` | Submission timestamp |
| `updated_at` | `timestamptz` | `NOT NULL DEFAULT now()` | Last modification timestamp |
| `deleted_at` | `timestamptz` | | Soft delete timestamp (`NULL` = active) |

---

### `inspection_photos`
Each IR can have multiple photos. Local URI is cleared once upload to Supabase Storage completes.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| `id` | `uuid` | `PRIMARY KEY DEFAULT gen_random_uuid()` | Unique photo identifier |
| `inspection_request_id` | `uuid` | `NOT NULL REFERENCES inspection_requests(id) ON DELETE CASCADE` | Parent IR record |
| `photo_url` | `text` | `NOT NULL` | Supabase Storage public or signed URL |
| `storage_path` | `text` | `NOT NULL` | Internal storage path for signed URL generation |
| `local_uri` | `text` | | Temporary local file path before upload (cleared after sync) |
| `is_synced` | `boolean` | `NOT NULL DEFAULT false` | Upload completion flag |
| `uploaded_by` | `uuid` | `NOT NULL REFERENCES profiles(id)` | Engineer who uploaded this photo |
| `uploaded_at` | `timestamptz` | `NOT NULL DEFAULT now()` | Upload timestamp |

---

### `generated_documents`
Tracks every document generation event for an inspection request.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| `id` | `bigserial` | `PRIMARY KEY` | Auto-incremented ID |
| `request_id` | `uuid` | `NOT NULL REFERENCES inspection_requests(id)` | FK to the source request |
| `template_id` | `integer` | `REFERENCES document_templates(id)` | FK to the template used |
| `generated_by` | `uuid` | `NOT NULL REFERENCES profiles(id)` | FK to the admin who generated |
| `docx_path` | `text` | | Supabase Storage path for the `.docx` file |
| `pdf_path` | `text` | | Supabase Storage path for the `.pdf` file |
| `docx_url` | `text` | | Public URL of the `.docx` file |
| `pdf_url` | `text` | | Public URL of the `.pdf` file |
| `local_docx_path` | `text` | | Local Windows filesystem path (desktop only) |
| `local_pdf_path` | `text` | | Local Windows filesystem path (desktop only) |
| `generated_at` | `timestamptz` | `NOT NULL DEFAULT now()` | When the generation was performed |

---

### `document_templates`
Registry of all DOCX templates available for document generation.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| `id` | `serial` | `PRIMARY KEY` | Auto-incremented ID |
| `name` | `text` | `NOT NULL` | Human-readable template name |
| `name_ar` | `text` | | Arabic name |
| `description` | `text` | | What this template is used for |
| `ir_type_id` | `uuid` | `REFERENCES ir_types(id)` | Associated IR type (`NULL` = general purpose) |
| `storage_path` | `text` | `NOT NULL` | Supabase Storage path to the `.docx` template file |
| `is_mock` | `boolean` | `NOT NULL DEFAULT false` | `true` for test/mock templates used during development |
| `is_active` | `boolean` | `NOT NULL DEFAULT true` | `false` = hidden from template picker |
| `created_by` | `uuid` | `REFERENCES profiles(id)` | Admin who registered the template |
| `created_at` | `timestamptz` | `NOT NULL DEFAULT now()` | Registration timestamp |

---

### `export_log`
Audit trail of every data export run by an admin.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| `id` | `bigserial` | `PRIMARY KEY` | Auto-incremented ID |
| `exported_by` | `uuid` | `NOT NULL REFERENCES profiles(id)` | Admin who ran the export |
| `export_type` | `text` | `NOT NULL` | Predefined export name e.g. `'by_village'`, `'generation_log'` |
| `filters_json` | `jsonb` | | JSON snapshot of the filter parameters used |
| `row_count` | `integer` | | Number of rows exported |
| `file_format` | `text` | `CHECK (file_format IN ('xlsx','csv'))` | Output format |
| `exported_at` | `timestamptz` | `NOT NULL DEFAULT now()` | Timestamp of the export |

---

### `notification_tokens`
Stores FCM (Android) and APNs (iOS) push tokens per user device.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| `id` | `bigserial` | `PRIMARY KEY` | Auto-incremented ID |
| `user_id` | `uuid` | `NOT NULL REFERENCES profiles(id) ON DELETE CASCADE` | The user who owns the token |
| `token` | `text` | `NOT NULL UNIQUE` | Device push token |
| `platform` | `text` | `NOT NULL CHECK (platform IN ('android','ios','windows'))` | Device platform |
| `notifications_enabled` | `boolean` | `NOT NULL DEFAULT true` | User preference per device |
| `created_at` | `timestamptz` | `NOT NULL DEFAULT now()` | Token registration timestamp |
| `updated_at` | `timestamptz` | `NOT NULL DEFAULT now()` | Last token refresh timestamp |

---

## SQL Creation Scripts

```sql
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
-- 1. profiles
-- ================================================================
CREATE TABLE public.profiles (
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

CREATE OR REPLACE FUNCTION public.enforce_superadmin_limit()
RETURNS TRIGGER AS $$
DECLARE
  v_superadmin_count integer;
BEGIN
  IF NEW.role = 'superadmin' AND (TG_OP = 'INSERT' OR OLD.role IS DISTINCT FROM 'superadmin') THEN
    SELECT count(*)
      INTO v_superadmin_count
      FROM public.profiles
     WHERE role = 'superadmin'
       AND id <> COALESCE(OLD.id, NEW.id);

    IF v_superadmin_count >= 2 THEN
      RAISE EXCEPTION 'Only two superadmins are allowed';
    END IF;
  END IF;

  RETURN NEW;
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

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

CREATE TRIGGER on_auth_user_created
  AFTER INSERT ON auth.users
  FOR EACH ROW EXECUTE FUNCTION public.handle_new_user();

CREATE TRIGGER profiles_protect_privileges
  BEFORE UPDATE ON public.profiles
  FOR EACH ROW EXECUTE FUNCTION public.protect_profile_privileges();

CREATE TRIGGER profiles_superadmin_limit
  BEFORE INSERT OR UPDATE ON public.profiles
  FOR EACH ROW EXECUTE FUNCTION public.enforce_superadmin_limit();

CREATE TRIGGER profiles_updated_at
  BEFORE UPDATE ON public.profiles
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();


-- ================================================================
-- 2. projects
-- ================================================================
CREATE TABLE public.projects (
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
-- 3. ir_types  (replaces work_types — adds prefix + atomic counter)
-- ================================================================
CREATE TABLE public.ir_types (
  id             uuid        PRIMARY KEY DEFAULT gen_random_uuid(),
  name           text        NOT NULL,
  name_ar        text,
  prefix         text        NOT NULL UNIQUE,
  current_number integer     NOT NULL DEFAULT 0,
  is_active      boolean     NOT NULL DEFAULT true,
  created_at     timestamptz NOT NULL DEFAULT now()
);

-- Seed default IR types
INSERT INTO public.ir_types (name, name_ar, prefix) VALUES
  ('Cable Laying',  'مد الكابلات',   'CAB'),
  ('Transformer',   'محول',          'TR'),
  ('Jointing',      'وصلات',         'JNT'),
  ('Civil Works',   'أعمال مدنية',   'CIV');

-- Atomic IR number generator — called via Supabase RPC on sync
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
-- 4. villages (lookup)
-- ================================================================
CREATE TABLE public.villages (
  id         serial      PRIMARY KEY,
  name       text        NOT NULL UNIQUE,
  created_at timestamptz NOT NULL DEFAULT now()
);


-- ================================================================
-- 5. inspection_requests
-- ================================================================
CREATE TABLE public.inspection_requests (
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

CREATE INDEX idx_ir_status        ON public.inspection_requests(status);
CREATE INDEX idx_ir_submitted_by  ON public.inspection_requests(submitted_by);
CREATE INDEX idx_ir_project_id    ON public.inspection_requests(project_id);
CREATE INDEX idx_ir_ir_type_id    ON public.inspection_requests(ir_type_id);
CREATE INDEX idx_ir_created_at    ON public.inspection_requests(created_at DESC);

CREATE TRIGGER inspection_requests_updated_at
  BEFORE UPDATE ON public.inspection_requests
  FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();


-- ================================================================
-- 6. inspection_photos
-- ================================================================
CREATE TABLE public.inspection_photos (
  id                     uuid        PRIMARY KEY DEFAULT gen_random_uuid(),
  inspection_request_id  uuid        NOT NULL REFERENCES public.inspection_requests(id) ON DELETE CASCADE,
  photo_url              text        NOT NULL,
  storage_path           text        NOT NULL,
  local_uri              text,
  is_synced              boolean     NOT NULL DEFAULT false,
  uploaded_by            uuid        NOT NULL REFERENCES public.profiles(id),
  uploaded_at            timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX idx_photos_request_id ON public.inspection_photos(inspection_request_id);


-- ================================================================
-- 7. generated_documents
-- ================================================================
CREATE TABLE public.generated_documents (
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

CREATE INDEX idx_generated_documents_request_id ON public.generated_documents(request_id);


-- ================================================================
-- 8. document_templates
-- ================================================================
CREATE TABLE public.document_templates (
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
VALUES
  ('General Inspection Form (Mock)', 'نموذج الفحص العام (تجريبي)', 'Mock template derived from FORM.docx for development testing', 'templates/mock_general_inspection.docx', true, true);


-- ================================================================
-- 9. export_log
-- ================================================================
CREATE TABLE public.export_log (
  id           bigserial   PRIMARY KEY,
  exported_by  uuid        NOT NULL REFERENCES public.profiles(id),
  export_type  text        NOT NULL,
  filters_json jsonb,
  row_count    integer,
  file_format  text        CHECK (file_format IN ('xlsx', 'csv')),
  exported_at  timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX idx_export_log_exported_by ON public.export_log(exported_by);
CREATE INDEX idx_export_log_exported_at ON public.export_log(exported_at DESC);


-- ================================================================
-- 10. notification_tokens
-- ================================================================
CREATE TABLE public.notification_tokens (
  id                    bigserial   PRIMARY KEY,
  user_id               uuid        NOT NULL REFERENCES public.profiles(id) ON DELETE CASCADE,
  token                 text        NOT NULL UNIQUE,
  platform              text        NOT NULL CHECK (platform IN ('android', 'ios', 'windows')),
  notifications_enabled boolean     NOT NULL DEFAULT true,
  created_at            timestamptz NOT NULL DEFAULT now(),
  updated_at            timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX idx_notification_tokens_user_id ON public.notification_tokens(user_id);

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

-- Helper: current user role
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

CREATE OR REPLACE FUNCTION public.protect_profile_privileges()
RETURNS TRIGGER AS $$
BEGIN
  IF public.current_user_is_superadmin() THEN
    RETURN NEW;
  END IF;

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

  RETURN NEW;
END;
$$ LANGUAGE plpgsql SECURITY DEFINER;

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

-- profiles: own row + superadmins see all
CREATE POLICY "profiles_select" ON public.profiles FOR SELECT
  USING (id = auth.uid() OR public.current_user_is_superadmin());
CREATE POLICY "profiles_update_own"   ON public.profiles FOR UPDATE USING (id = auth.uid());
CREATE POLICY "profiles_update_superadmin" ON public.profiles FOR UPDATE USING (public.current_user_is_superadmin());

-- projects: approved users read; superadmin write
CREATE POLICY "projects_select" ON public.projects FOR SELECT USING (auth.uid() IS NOT NULL AND is_active = true AND public.current_user_can_access());
CREATE POLICY "projects_admin"  ON public.projects FOR ALL   USING (public.current_user_is_superadmin());

-- ir_types: approved users read; superadmin write
CREATE POLICY "ir_types_select" ON public.ir_types FOR SELECT USING (auth.uid() IS NOT NULL AND is_active = true AND public.current_user_can_access());
CREATE POLICY "ir_types_admin"  ON public.ir_types FOR ALL   USING (public.current_user_is_superadmin());

-- villages: approved users read
CREATE POLICY "villages_read" ON public.villages FOR SELECT USING (auth.uid() IS NOT NULL AND public.current_user_can_access());

-- inspection_requests: approved users see own; admins, viewers, and superadmins see all
CREATE POLICY "requests_select" ON public.inspection_requests FOR SELECT
  USING (public.current_user_can_access() AND (submitted_by = auth.uid() OR public.current_user_role() IN ('superadmin', 'admin', 'viewer')));
CREATE POLICY "requests_insert" ON public.inspection_requests FOR INSERT
  WITH CHECK (public.current_user_can_access() AND public.current_user_role() IN ('superadmin', 'admin', 'inspector') AND submitted_by = auth.uid());
CREATE POLICY "requests_update" ON public.inspection_requests FOR UPDATE
  USING (public.current_user_can_access() AND (public.current_user_role() IN ('superadmin', 'admin')
      OR (submitted_by = auth.uid() AND status IN ('draft', 'pending_sync'))));

-- inspection_photos: uploader sees own; admins and superadmins see all
CREATE POLICY "photos_select" ON public.inspection_photos FOR SELECT
  USING (public.current_user_can_access() AND (uploaded_by = auth.uid() OR public.current_user_role() IN ('superadmin', 'admin', 'viewer')));
CREATE POLICY "photos_insert" ON public.inspection_photos FOR INSERT
  WITH CHECK (uploaded_by = auth.uid());

-- generated_documents: approved admin/viewer and superadmin read; admin/superadmin insert
CREATE POLICY "docs_select" ON public.generated_documents FOR SELECT
  USING (public.current_user_can_access() AND public.current_user_role() IN ('superadmin', 'admin', 'viewer'));
CREATE POLICY "docs_insert" ON public.generated_documents FOR INSERT
  WITH CHECK (public.current_user_is_superadmin() OR public.current_user_role() = 'admin');

-- document_templates: approved users read active; superadmin write
CREATE POLICY "templates_select"    ON public.document_templates FOR SELECT
  USING (auth.uid() IS NOT NULL AND is_active = true AND public.current_user_can_access());
CREATE POLICY "templates_admin_all" ON public.document_templates FOR ALL
  USING (public.current_user_is_superadmin());

-- export_log: superadmin only
CREATE POLICY "export_log_admin" ON public.export_log FOR ALL
  USING (public.current_user_is_superadmin());

-- notification_tokens: users manage their own tokens
CREATE POLICY "notif_tokens_own" ON public.notification_tokens FOR ALL
  USING (user_id = auth.uid());
```

---

## Supabase Storage Buckets

| Bucket | Access | Path Pattern | Description |
|--------|--------|-------------|-------------|
| `inspection-documents` | Private (authenticated) | `docx/{ir_number}/{ir_number}.docx` | Generated DOCX files |
| `inspection-documents` | Private (authenticated) | `pdf/{ir_number}/{ir_number}.pdf` | Generated PDF files |
| `inspection-photos` | Private (authenticated) | `photos/{request_id}/{photo_id}.jpg` | IR inspection photos |
| `document-templates` | Private (superadmin only) | `templates/{filename}.docx` | DOCX template files |

---

## Summary of Changes from v1.1

| v1.1 | v1.3 |
|------|------|
| `inspection_requests.id` = `bigserial` used as doc number | `id` = `uuid`; dedicated `ir_number` text field (e.g. `CAB-0042`) assigned via RPC |
| `work_types` flat lookup table | `ir_types` with `prefix` + atomic `current_number` counter |
| No projects concept | `projects` table — every IR belongs to a project |
| No photos | `inspection_photos` table with local URI → Storage sync |
| Status: `pending/in_progress/completed/cancelled` | Status: `draft/pending_sync/submitted/generated/approved/rejected` |
| `inspection_requests` had 9 columns | Expanded to 21 columns — adds location, chainage, drawing_number, cable_size, drum_number, quantity_unit, gps_latitude, gps_longitude, ir_number, project_id, ir_type_id, is_synced, deleted_at |
| `document_templates.work_type` = text FK | `document_templates.ir_type_id` = uuid FK to `ir_types` |
| `profiles` had no email/phone | Added `email` and `phone` columns |
| No approval workflow | Added `requested_role`, `approval_status`, approval RPCs, and 2-superadmin enforcement |
