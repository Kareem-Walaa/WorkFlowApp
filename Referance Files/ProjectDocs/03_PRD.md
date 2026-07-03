# Product Requirements Document (PRD)
# Inspection Workflow Management System

> **Version**: 1.2 — Updated
> **Date**: 2026-06-28
> **Author**: Kareem
> **Status**: Approved — Updated with QC IR domain model

---

## 1. Executive Summary

The Inspection Workflow Management System replaces the current single-user Python desktop
tool with a **full-stack cross-platform application** built on **.NET MAUI (C#)** and
**Supabase**. The system enables field inspectors to log inspection requests from **both
mobile and desktop** depending on their situation, allows administrators to generate
high-fidelity Arabic Word and PDF documents from **multiple configurable templates**, sends
**push notifications** to inspectors when their request is processed, and provides a rich
**multi-format export and reporting system**. The full UI is available in both **Arabic
(RTL) and English (LTR)** with a language toggle.

---

## 2. Problem Statement

The existing Python desktop tool has the following limitations:

- **Single-user, single-machine**: Only one operator can access the tool at a time.
- **No authentication**: Anyone who runs the script gains full access to all data.
- **No role separation**: There is no concept of inspector vs. admin vs. viewer.
- **No mobile support**: Field inspectors must return to the office to log requests.
- **No status tracking**: Once a request is submitted there is no visibility into whether
  the corresponding documents have been generated.
- **No dashboards**: Managers cannot see inspection completion rates or trends.
- **Fragile local-only logging**: All records live in a single Excel file on one PC.

---

## 3. Goals & Success Criteria

| Goal | Success Criteria |
|------|-----------------|
| Multi-user access | Multiple inspectors can log simultaneously from mobile devices |
| Secure access | Login required; unauthorized users cannot view any data |
| Role-based permissions | Admins generate docs; Inspectors log; Viewers see dashboards |
| Mobile logging | Inspector can log a new request in < 2 minutes on Android/iOS |
| Document generation | Admin generates DOCX + PDF in < 30 seconds on Windows |
| Status tracking | Mobile users can see "Pending" / "Completed" status in real time |
| Dashboard | Admin sees completion rate, pending count, and village breakdown charts |
| Offline capability | Basic form entry works offline; syncs when connectivity is restored |

---

## 4. User Roles & Permissions

### 4.1 Role Definitions

| Role | Description |
|------|-------------|
| **Admin** | Full system access. Can view all requests, generate documents, manage users, and view all dashboards. |
| **Inspector** | Can log new inspection requests from mobile. Can track the status of their own submissions. |
| **Viewer** | Read-only access. Can browse completed requests and view dashboards. Cannot create or generate. |

### 4.2 Feature Access Matrix

| Feature | Admin | Inspector | Viewer |
|---------|-------|-----------|--------|
| Login / Logout | ✅ | ✅ | ✅ |
| Submit new inspection request (mobile OR desktop) | ✅ | ✅ | ❌ |
| View all inspection requests | ✅ | Own only | ✅ |
| Generate DOCX + PDF | ✅ | ❌ | ❌ |
| Select document template per request | ✅ | ❌ | ❌ |
| View generated documents / download PDF | ✅ | Own only | ✅ |
| Receive push notification (request completed) | ✅ | ✅ | ✅ |
| View dashboards | ✅ | Limited | ✅ |
| Manage users (invite, assign roles) | ✅ | ❌ | ❌ |
| Export logs (Excel / CSV / custom queries) | ✅ | ❌ | ❌ |
| Switch UI language (Arabic / English) | ✅ | ✅ | ✅ |

---

## 5. Platform Requirements

### 5.1 Desktop Application (Windows)
- Built with **.NET MAUI** targeting Windows (WinUI 3).
- Inspectors **and** Admins can log new inspection requests from the desktop UI.
- Document generation using **MS Word COM Interop** for high-fidelity Arabic PDF output.
- Admin selects a **document template** appropriate for the work type / situation.
- Generated PDF uploaded to **Supabase Storage** after local generation.
- Inspection request status updated to `"Completed"` after generation.
- Admin can run **custom export queries** to download logs as Excel/CSV.

### 5.2 Mobile Application (Android & iOS)
- Same **.NET MAUI** codebase, different platform target.
- Inspectors **and** Admins can log new inspection requests from mobile.
- Works offline for basic form entry; syncs to Supabase when connected.
- Real-time status updates via Supabase Realtime subscriptions.
- **Push notifications** sent when a request transitions to `"Completed"`.

---

## 6. IR Number Generation

IR numbers are unique per IR type and assigned atomically to prevent duplicates under concurrent usage.

### 6.1 Format

Each IR Type defines a short prefix. The global counter for that type increments atomically inside a PostgreSQL transaction via a Supabase RPC call at sync time.

| IR Type | Prefix | Example Numbers |
|---------|--------|----------------|
| Cable Laying | `CAB` | CAB-0001, CAB-0002, CAB-0127 |
| Transformer | `TR` | TR-0001, TR-0002, TR-0003 |
| Jointing | `JNT` | JNT-0001, JNT-0002, JNT-0003 |
| Civil Works | `CIV` | CIV-0001, CIV-0002, CIV-0003 |

- While offline, `ir_number` is `NULL`. The IR is stored locally as `draft` / `pending_sync`.
- On sync, the mobile or desktop client calls `get_next_ir_number(ir_type_id)` — the RPC locks the row, increments the counter, and returns the formatted number atomically.
- The generated `ir_number` is then written to the `inspection_requests` row and status advances to `submitted`.

### 6.2 IR Status Lifecycle

```
[Mobile — offline]   draft ──► pending_sync
                                    │
[On sync]                           ▼
                              submitted
                                    │
[Desktop Admin]                     ▼
                              generated
                                    │
[Phase 2 — Manager]                 ▼
                          approved / rejected
```

| Status | Badge Colour | Set By | Meaning |
|--------|-------------|--------|---------|
| `draft` | Grey | Mobile (offline) | Created locally, IR number not yet assigned |
| `pending_sync` | Orange | Mobile (queued) | Queued for upload; awaiting connectivity |
| `submitted` | Blue | Supabase (on sync) | Successfully uploaded; IR number assigned |
| `generated` | Green | Desktop Admin | Word + PDF generated |
| `approved` | Teal | Manager (Phase 2) | Reviewed and approved |
| `rejected` | Red | Manager (Phase 2) | Rejected; engineer must revise |

---

## 7. Functional Requirements

### 7.1 Authentication Module
- **FR-AUTH-01**: The system shall require users to log in with an email and password.
- **FR-AUTH-02**: On first launch, the user shall see a login screen; no content is
  accessible without a valid session.
- **FR-AUTH-03**: Admins shall be able to invite new users from the dashboard.
- **FR-AUTH-04**: Invited users shall receive an email link to set their password.
- **FR-AUTH-05**: The system shall persist the session token between app restarts.

### 7.2 Inspection Request Logging (Inspector / Admin — Both Platforms)
- **FR-LOG-01**: A new inspection request form shall be available on **both desktop and
  mobile** for users with the Inspector or Admin role.
- **FR-LOG-02**: The form shall collect the following fields:
  - Project (required, dropdown from `projects` table)
  - IR Type (required, dropdown from `ir_types` table — determines IR number prefix)
  - Village (required, dropdown from `villages` lookup table)
  - Location (required, text — textual description of inspection site)
  - Chainage (optional, text — e.g. `CH 1+250`)
  - Route Name (optional, text)
  - Drawing Number (optional, text)
  - Cable Size (optional, text — e.g. `3×185mm² XLPE`)
  - Drum Number (optional, text)
  - Quantity (optional, numeric) + Unit (optional, select: m / kg / pcs / m² / m³)
  - Inspection Date (required, date picker)
  - Notes / Remarks (optional, textarea)
- **FR-LOG-03**: On submission, the request shall be saved with status `"draft"` (offline)
  or `"submitted"` (online) and `submitted_by` set to the authenticated user's ID.
- **FR-LOG-04**: The form shall validate all required fields before submission.
- **FR-LOG-05**: The system shall show a success confirmation after submission.
- **FR-LOG-06**: The form shall function offline; queued submissions shall sync automatically
  when internet connectivity is restored.
- **FR-LOG-07**: On mobile, GPS coordinates (`gps_latitude`, `gps_longitude`) shall be
  captured automatically at form submission time.
- **FR-LOG-08**: On mobile, the engineer may attach one or more photos to the IR using
  the device camera or photo gallery.

### 7.3 Requests List & Tracking
- **FR-LIST-01**: The requests list shall display all accessible requests for the user's role.
- **FR-LIST-02**: Each row shall show: IR Number, Project, Village, IR Type, Inspection Date, Status badge.
- **FR-LIST-03**: Status badges: `Draft` (grey), `Pending Sync` (orange), `Submitted` (blue), `Generated` (green), `Approved` (teal), `Rejected` (red).
- **FR-LIST-04**: Tapping/clicking a row opens a detail view with all fields and attached photos.
- **FR-LIST-05**: The list shall support search by IR number, village, location, and route; and filter by status, project, IR type, and date range.
- **FR-LIST-06**: The list shall update in real time when any request status changes.

### 7.4 Document Generation (Admin — Desktop Only)
- **FR-GEN-01**: Admin selects a `submitted` request from the list and clicks "Generate Document".
- **FR-GEN-02**: Before generating, the system presents a **template selection step**.
  The Admin selects the appropriate document template; the list is filtered by the IR's `ir_type_id`.
- **FR-GEN-03**: The system generates a DOCX file by filling the selected template with
  all request field data using `{{PLACEHOLDER}}` token replacement.
- **FR-GEN-04**: Mock/test templates (derived from `FORM.docx`) shall be available for
  development and testing before real templates are finalized.
- **FR-GEN-05**: The system converts the DOCX to PDF using MS Word COM Interop.
- **FR-GEN-06**: Generated files are saved locally to `Word_Output/{ir_number}.docx` and
  `PDF_Output/{ir_number}.pdf`.
- **FR-GEN-07**: The generated DOCX and PDF are uploaded to Supabase Storage.
- **FR-GEN-08**: The request's `status` is updated to `"generated"`, and `docx_path`,
  `pdf_path`, `generated_at`, and `template_id` are recorded in the `generated_documents` table.
- **FR-GEN-09**: All generated document events are logged for export and auditing purposes.
- **FR-GEN-10**: If a document has already been generated for a request, the UI shall
  warn the user before overwriting.
- **FR-GEN-11**: Upon generation completion, a **push notification** is dispatched to the
  inspector who submitted the request.
- **FR-GEN-12**: Admin may view attached inspection photos from the IR detail panel before
  or after generation.

### 7.5 Dashboard
- **FR-DASH-01**: The dashboard shall display the following KPI cards:
  - Total inspection requests
  - Completed this month
  - Pending requests
  - Number of active inspectors
- **FR-DASH-02**: A bar or donut chart shall show inspection counts grouped by village.
- **FR-DASH-03**: A line chart shall show request submissions over the last 30 days.
- **FR-DASH-04**: Dashboard data shall refresh automatically when new data arrives.

### 7.6 User Management (Admin)
- **FR-USER-01**: Admins shall see a list of all registered users with their roles.
- **FR-USER-02**: Admins shall be able to change a user's role (Admin / Inspector / Viewer).
- **FR-USER-03**: Admins shall be able to deactivate (disable) a user account.
- **FR-USER-04**: Admins shall be able to invite a new user by entering their email.

### 7.7 Document Templates Management (Admin)
- **FR-TPL-01**: Admins shall see a list of all registered document templates.
- **FR-TPL-02**: Each template record shall include: name, Arabic name, description,
  associated IR type, storage path, and active/inactive status.
- **FR-TPL-03**: For v1.0, **mock templates** derived from `FORM.docx` shall be
  pre-seeded into the system to enable testing of the full generation pipeline.
- **FR-TPL-04**: New templates may be added by uploading a `.docx` file with the
  standard `{{PLACEHOLDER}}` token format.
- **FR-TPL-05**: Templates may be linked to a specific IR type; `NULL` ir_type_id
  means the template is available for all IR types.

### 7.8 Project Management (Admin)
- **FR-PROJ-01**: Admins shall be able to create new projects with: name, client,
  consultant, contractor, and location.
- **FR-PROJ-02**: Admins shall be able to archive (soft-delete) a project; archived
  projects are hidden from the IR form dropdown but their historical IRs remain visible.
- **FR-PROJ-03**: Admins shall be able to manage IR types: add new types with a name
  and unique prefix; activate/deactivate types.
- **FR-PROJ-04**: IR type `current_number` counters shall be readable by admins for
  auditing but never editable directly — always incremented via the atomic RPC only.

### 7.9 Export & Reporting (Admin)
- **FR-EXP-01**: Admins shall be able to run **predefined export queries** and download
  the results as Excel (`.xlsx`) or CSV.
- **FR-EXP-02**: The following standard exports shall be available at launch:
  - All requests in a date range.
  - Generated requests by village.
  - Generated requests by IR type.
  - All requests submitted by a specific inspector.
  - All requests by project.
  - Document generation log (mirrors the current `LOG.xlsx` format).
- **FR-EXP-03**: Custom filter combinations (project + IR type + village + date range + status)
  shall be composable before exporting.
- **FR-EXP-04**: Each export shall include a timestamp and the identity of the user who
  ran the export.

### 7.10 Push Notifications (All Roles)
- **FR-NOTIF-01**: The system shall send a push notification to the submitting inspector
  (and optionally to all admins) when a request's status changes to `"Completed"`.
- **FR-NOTIF-02**: The notification payload shall include: request ID, village, work type,
  and a deep link to the request detail screen.
- **FR-NOTIF-03**: Users shall be able to toggle notification preferences in the app
  settings.
- **FR-NOTIF-04**: Notifications shall use **Supabase Edge Functions** + a push provider
  (Firebase Cloud Messaging for Android, APNs for iOS).

### 7.11 Localization (All Roles)
- **FR-L10N-01**: The full UI shall be available in **Arabic (RTL)** and **English (LTR)**.
- **FR-L10N-02**: Users shall be able to switch languages from the app settings at any
  time without restarting the app.
- **FR-L10N-03**: All form labels, status badges, error messages, and navigation items
  shall have both Arabic and English translations.
- **FR-L10N-04**: Generated documents shall remain in **Arabic** regardless of the UI
  language setting, as they follow the original Arabic Word template.

---

## 8. Non-Functional Requirements

| Requirement | Specification |
|-------------|--------------|
| Performance | IR list loads < 1 second for 500 records; app cold start < 3 seconds |
| Scalability | Support 100+ concurrent users; 100,000+ IR records without query degradation |
| Security | All API calls authenticated with JWT; RLS enforced at DB level; anon key only in mobile |
| Availability | Supabase-hosted backend (99.9% uptime SLA) |
| Offline | Full form entry works offline after initial login; auto-syncs when internet is restored |
| Data Integrity | Atomic IR number generation via RPC; foreign key constraints; soft deletes only |
| Localization | UI supports both Arabic (RTL) and English (LTR) |
| Document quality | PDF generation must preserve Arabic text shaping and RTL layout |
| Auditability | Every IR has `created_by` and `updated_at`; export log maintained in `export_log` table |

---

## 9. Technology Stack

| Layer | Technology | Rationale |
|-------|-----------|-----------|
| Desktop + Mobile UI | .NET MAUI (C# + XAML) | Single codebase, WinUI 3 on desktop |
| Architecture Pattern | MVVM + CommunityToolkit.Mvvm | Clean separation of UI and logic |
| Auth | Supabase Auth | Built-in JWT, email/password, invite flow |
| Database | Supabase (PostgreSQL) | Already in use; adds RLS, Realtime, Storage |
| DOCX editing | MiniWord | Free, cross-platform, supports placeholder replacement |
| PDF on Desktop | MS Word COM Interop | Best-in-class Arabic text rendering |
| PDF on Mobile | Syncfusion (Community) or QuestPDF | Free tier, cross-platform |
| Excel logging | ClosedXML | Clean API for Excel table management (Windows only) |
| Charts | Syncfusion.Maui.Charts | Cross-platform, free community license |
| PDF/DOCX Cloud Storage | Supabase Storage | Free tier, generates public URLs |

---

## 10. Out of Scope (v1.0)

- Offline PDF generation on mobile (form logging works offline; generation requires sync).
- Integration with Google Sheets or Office 365 Online (planned for v1.2).
- Multi-language document templates (Arabic only for generated documents in v1.0).
- Custom report builder UI (predefined query exports only in v1.0).

---

## 11. Resolved Questions ✅

| # | Question | Answer | Impact |
|---|----------|--------|--------|
| Q1 | Should inspectors submit requests on mobile only, or also on desktop? | **Both — depends on situation and user type.** | Logging form on both platforms. Both are first-class citizens for request submission. |
| Q2 | Is a single `FORM.docx` template sufficient? | **Multiple templates planned.** Mock templates derived from `FORM.docx` for v1.0 testing. | Added `document_templates` table and template-selection step in generation flow (FR-TPL, §7.7). |
| Q3 | Should `LOG.xlsx` be retired? | **No — extended.** Many types of exportable logs with special queries. | Added FR-EXP module with multiple predefined export types and composable filters (§7.9). |
| Q4 | Are push notifications required for v1.0? | **Yes.** | Added FR-NOTIF module with FCM/APNs integration via Supabase Edge Functions (§7.10). |
| Q5 | What languages should the UI support? | **Both Arabic (RTL) and English (LTR)** with a toggle. | Added FR-L10N module (§7.11). Documents remain Arabic-only regardless of UI language. |
| Q6 | How are IR numbers generated uniquely across concurrent users? | **Atomic PostgreSQL RPC** (`get_next_ir_number`). | Added IR Number Generation section (§6). `ir_types` table holds prefix + atomic counter. `ir_number` is NULL offline; assigned on sync. |
| Q7 | Should IRs belong to a project? | **Yes — every IR must be linked to a project.** | Added `projects` table and `project_id` FK on `inspection_requests`. Added Project Management module (§7.8). |
| Q8 | Should photos be attachable to IRs? | **Yes — on mobile.** | Added `inspection_photos` table, photo capture requirement (FR-LOG-08), photo viewer in desktop detail panel (FR-GEN-12), and `inspection-photos` Storage bucket. |
| Q9 | What IR status lifecycle is needed for offline-first mobile? | **6-state lifecycle**: draft → pending_sync → submitted → generated → approved → rejected. | Replaced old 4-state lifecycle (pending/in_progress/completed/cancelled). Status lifecycle documented in §6.2. |
