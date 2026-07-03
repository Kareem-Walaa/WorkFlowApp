-- Add second superadmin: moe.khodry@gmail.com
-- Date: 2026-07-03
-- Run in the Supabase SQL Editor (as postgres / service role — bypasses RLS by design).
--
-- The system allows a max of 2 superadmins (enforced by the
-- profiles_superadmin_limit trigger). Run this ONCE. If you also run
-- 2026_07_03_seed_template_data.sql (which creates 1 demo superadmin),
-- this will be the 2nd and final one — the trigger will block a 3rd.
--
-- Set a real password below before running (temp password shown is a placeholder —
-- share it with your friend privately and have them change it after first login).

BEGIN;

ALTER TABLE public.profiles DISABLE TRIGGER profiles_protect_privileges;

DO $$
DECLARE
  v_password_hash text := crypt('fakahny123#', gen_salt('bf'));
  v_user_id       uuid := gen_random_uuid();
  v_email         text := 'moe.khodry@gmail.com';
BEGIN
  -- Only create the auth user if it doesn't already exist
  IF NOT EXISTS (SELECT 1 FROM auth.users WHERE email = v_email) THEN
    INSERT INTO auth.users (
      id, instance_id, aud, role, email, encrypted_password,
      email_confirmed_at, raw_app_meta_data, raw_user_meta_data,
      created_at, updated_at, confirmation_token, recovery_token,
      email_change_token_new, email_change
    ) VALUES (
      v_user_id, '00000000-0000-0000-0000-000000000000', 'authenticated', 'authenticated',
      v_email, v_password_hash, now(),
      '{"provider":"email","providers":["email"]}', '{"full_name":"Moe Khodry"}',
      now(), now(), '', '', '', ''
    );

    INSERT INTO auth.identities (
      id, provider_id, user_id, identity_data, provider, last_sign_in_at, created_at, updated_at
    ) VALUES (
      gen_random_uuid(), v_user_id::text, v_user_id,
      jsonb_build_object('sub', v_user_id::text, 'email', v_email),
      'email', now(), now(), now()
    );
  ELSE
    SELECT id INTO v_user_id FROM auth.users WHERE email = v_email;
  END IF;

  -- handle_new_user() trigger seeds a default profiles row on the auth.users insert above.
  -- Promote it to superadmin (approved by itself, since it's a bootstrap action).
  UPDATE public.profiles SET
    role = 'superadmin',
    requested_role = 'admin',
    approval_status = 'approved',
    approved_at = now(),
    is_active = true,
    full_name = 'Moe Khodry'
  WHERE id = v_user_id;
END $$;

ALTER TABLE public.profiles ENABLE TRIGGER profiles_protect_privileges;

COMMIT;

-- moe.khodry@gmail.com / ChangeMe!2026  (superadmin — change password after first login)
