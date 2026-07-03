# QC Inspection Request (IR) Automation System
## Product Requirements Document & Database Schema
### Technical Design Document — Version 1.0

| Field | Value |
|---|---|
| **Project Name** | QC Inspection Request (IR) Automation System |
| **Document Type** | Product Requirements Document (PRD) + Database Schema |
| **Version** | 1.0 |
| **Date** | 25 June 2026 |
| **Audience** | AI Development Agent / Software Engineers |
| **Status** | Ready for Development |

---

## Table of Contents

1. [Project Overview](#1-project-overview)
2. [Technology Stack](#2-technology-stack)
3. [System Architecture](#3-system-architecture)
4. [User Roles & Permissions](#4-user-roles--permissions)
5. [System Modules & Features](#5-system-modules--features)
6. [IR Number Generation](#6-ir-number-generation)
7. [IR Status Lifecycle](#7-ir-status-lifecycle)
8. [Word Template & Document Generation](#8-word-template--document-generation)
9. [Database Schema](#9-database-schema)
10. [Folder Structure](#10-folder-structure)
11. [Development Phases](#11-development-phases)
12. [Non-Functional Requirements](#12-non-functional-requirements)
13. [Future Features](#13-future-features-phase-5)

---

## 1. Project Overview

*A comprehensive system to digitize and automate the full lifecycle of QA/QC Inspection Requests on construction sites.*

### 1.1 Objective

Develop a complete Inspection Request (IR) management system for QA/QC engineers working on construction sites. The system allows engineers to collect inspection data directly from mobile phones — even without internet access — then automatically synchronize, generate documents, and maintain records.

### 1.2 Problem Statement

- Engineers manually write IR data on paper in the field
- Data is manually re-entered into Excel registers
- Word/PDF IR documents are filled in manually — slow and error-prone
- No visibility into which engineer created or modified an IR
- No offline capability; no internet on site means no data capture
- IR numbering is manual and subject to duplicates

### 1.3 Goals

- Eliminate paper notes and manual Excel entry
- Automatically generate IR numbers (per type, atomic, no duplicates)
- Generate Word and PDF IR documents from templates
- Update Excel register automatically on PDF generation
- Support multiple engineers with role-based access
- Fully offline-capable with automatic background synchronization
- Track attribution — every IR linked to the authenticated creator
- Scalable to 100,000+ IR records and 100+ concurrent users

---

## 2. Technology Stack

*The system uses three distinct runtime environments: a mobile app, a cloud backend, and a desktop application.*

### 2.1 Full Stack Overview

| Layer | Technology | Purpose | Version |
|---|---|---|---|
| **Mobile** | Expo / React Native | Cross-platform mobile app (iOS & Android) | SDK Latest |
| **Mobile** | TypeScript | Type-safe development across all modules | 5.x |
| **Mobile** | Expo Router | File-based navigation and routing | Latest |
| **Mobile** | React Hook Form + Zod | Form management and schema validation | Latest |
| **Mobile** | Expo SQLite | Offline-first local database storage | Latest |
| **Mobile** | Expo Camera / Image Picker | Photo capture for inspection records | Latest |
| **Mobile** | Expo Location | GPS coordinate capture at IR creation | Latest |
| **Mobile** | TanStack Query | Server-state management and sync | 5.x |
| **Mobile** | React Native Paper | UI component library | Latest |
| **Backend** | Supabase PostgreSQL | Primary relational database | 15+ |
| **Backend** | Supabase Auth | Email/password authentication | Latest |
| **Backend** | Supabase Storage | Photo and PDF file storage | Latest |
| **Backend** | Supabase RLS | Row-level security policies per role | Latest |
| **Backend** | Supabase Edge Functions | Atomic IR number generation (RPC) | Deno |
| **Desktop** | Python 3.12+ | Desktop application runtime | 3.12 |
| **Desktop** | PySide6 | Native GUI framework | 6.x |
| **Desktop** | python-docx | Word template population | 1.x |
| **Desktop** | docx2pdf | Word-to-PDF conversion | Latest |
| **Desktop** | openpyxl | Excel register update | Latest |
| **Desktop** | supabase-py | Python SDK for Supabase | Latest |
| **Desktop** | pandas | Data processing and export | 2.x |
| **Desktop** | Pillow | Image compression and processing | Latest |
| **Desktop** | python-dotenv | Environment variable management | Latest |

---

## 3. System Architecture

*Three-tier architecture: mobile edge (offline-first), cloud backend (Supabase), and desktop client (Python).*

### 3.1 Component Diagram

```
┌─────────────────────────────────────────────────────┐
│            MOBILE APP (Expo / React Native)         │
│  Login · Create IR · Upload Photos · GPS · Offline  │
│              Local SQLite Database                   │
└──────────────────────┬──────────────────────────────┘
                       │ HTTPS / Supabase SDK
                       │ (Auto-sync when online)
                       ▼
┌─────────────────────────────────────────────────────┐
│                    SUPABASE                         │
│  PostgreSQL · Auth · Storage · RLS · Edge Functions │
└──────────────────────┬──────────────────────────────┘
                       │ REST / Supabase SDK
                       ▼
┌─────────────────────────────────────────────────────┐
│         PYTHON DESKTOP APPLICATION (PySide6)        │
│  Generate Word · Generate PDF · Update Excel        │
│  Download Photos · Dashboard · User Management      │
└─────────────────────────────────────────────────────┘
```

### 3.2 Offline Workflow

- Engineer opens app — no internet required after initial login
- IR is created and saved to local SQLite with `status = Pending Sync`
- Photos are stored as local URIs in SQLite
- When internet is restored, background sync triggers automatically
- Photos are uploaded to Supabase Storage first, then IR record is uploaded
- Local record is updated with remote UUID and `status = Synced`

### 3.3 Online Workflow

- Engineer logs in → Auth token stored securely
- Creates IR → immediately synced to Supabase PostgreSQL
- Desktop app polls / queries Supabase for new Submitted IRs
- Operator selects IR(s) → Word template populated → PDF generated
- Excel register appended → IR status updated to `Generated`

---

## 4. User Roles & Permissions

*Role-based access control enforced at the database level via Supabase Row Level Security (RLS).*

### 4.1 Role Definitions

| Role | Scope | Permissions |
|---|---|---|
| **QC Engineer** | Own records only | Login, create IR, edit own IR, upload photos, view own IRs |
| **QC Manager** | All records | View all IRs, search, filter, generate PDFs, export Excel |
| **Admin** | Full system | Everything above + delete IRs, manage users, manage projects |

### 4.2 RLS Policy Rules

- **Engineers:** `SELECT / INSERT / UPDATE` on own rows only (`WHERE created_by = auth.uid()`)
- **Managers:** `SELECT` on all rows; cannot `INSERT / UPDATE / DELETE`
- **Admins:** Full access with no restrictions
- **NEVER** expose service role key to the mobile app — use anon key only
- Mobile app uses `auth.uid()` injected server-side; client cannot spoof `created_by`

---

## 5. System Modules & Features

### 5.1 Mobile Application Modules

| Module | Key Features |
|---|---|
| **Login / Auth** | Email + password via Supabase Auth; secure token storage; auto-refresh |
| **Dashboard** | Summary stats: pending, synced, generated counts; recent IRs list |
| **New IR Form** | Full form with validation (Zod); project, type, location, GPS, quantity, remarks |
| **Edit IR** | Edit own draft/pending IRs; re-upload photos |
| **Photo Upload** | Camera + gallery picker; local compression (Pillow equivalent); offline queue |
| **GPS Capture** | Auto-capture lat/long at form submission; display on map |
| **Offline Sync** | Background sync; conflict resolution via `updated_at` (last-write-wins) |
| **User Profile** | View name, role, email; change password |
| **Settings** | Sync interval; notification preferences |

### 5.2 Desktop Application Modules

| Module | Key Features |
|---|---|
| **Login** | Supabase Auth login; role-aware UI visibility |
| **Dashboard** | Counts by status; bar chart by project; recent activity feed |
| **IR Search & Filter** | Filter by project, type, engineer, date range, status |
| **Generate Word** | Populate template with `{{placeholders}}`; preview before save |
| **Generate PDF** | docx2pdf conversion; auto-save to `/generated/pdf/` |
| **Excel Register** | Append row to master register via openpyxl; backup on each run |
| **Photo Viewer** | Download photos from Supabase Storage; display in IR detail view |
| **Reports** | Export filtered IR list to Excel/CSV |
| **User Management (Admin)** | Create / disable users; assign roles; view login history |
| **Project Management** | Add / archive projects; manage IR types and prefixes |

---

## 6. IR Number Generation

*IR numbers must be unique per IR type and generated atomically to prevent duplicates under concurrent usage.*

### 6.1 Format

Each IR Type defines a prefix. The global counter for that type is incremented atomically inside a PostgreSQL transaction (or Supabase RPC).

| IR Type | Prefix | Example Numbers |
|---|---|---|
| Cable Laying | `CAB` | CAB-0001, CAB-0002, CAB-0127 |
| Transformer | `TR` | TR-0001, TR-0002, TR-0003 |
| Jointing | `JNT` | JNT-0001, JNT-0002, JNT-0003 |
| Civil Works | `CIV` | CIV-0001, CIV-0002, CIV-0003 |

### 6.2 Atomic Counter RPC (PostgreSQL)

```sql
CREATE OR REPLACE FUNCTION get_next_ir_number(p_ir_type_id UUID)
RETURNS TEXT AS $$
DECLARE
  v_prefix TEXT;
  v_next   INTEGER;
BEGIN
  SELECT prefix, current_number + 1
    INTO v_prefix, v_next
    FROM ir_types WHERE id = p_ir_type_id FOR UPDATE;

  UPDATE ir_types SET current_number = v_next WHERE id = p_ir_type_id;

  RETURN v_prefix || '-' || LPAD(v_next::TEXT, 4, '0');
END;
$$ LANGUAGE plpgsql;
```

---

## 7. IR Status Lifecycle

*Each IR passes through defined statuses. Transitions are enforced at the API and RLS policy level.*

### 7.1 Status Definitions

| Status | Set By | Meaning |
|---|---|---|
| `Draft` | Mobile app (offline) | Created locally, not yet synced to server |
| `Pending Sync` | Mobile app (offline) | Queued for upload when connectivity returns |
| `Submitted` | Supabase (on sync) | Successfully uploaded to cloud database |
| `Generated` | Desktop app | Word + PDF have been generated and saved |
| `Approved` | Manager (future) | Manager has reviewed and approved the IR |
| `Rejected` | Manager (future) | Manager has rejected; engineer must revise |

**Flow:**
```
Draft → Pending Sync → Submitted → Generated → Approved
                                             ↘ Rejected
```

---

## 8. Word Template & Document Generation

*The desktop app populates a pre-designed Word template using python-docx. All dynamic fields use `{{PLACEHOLDER}}` syntax.*

### 8.1 Template Placeholders

| Placeholder | Source Field |
|---|---|
| `{{IR_NUMBER}}` | `inspection_requests.ir_number` |
| `{{PROJECT}}` | `projects.name` |
| `{{DATE}}` | `inspection_requests.inspection_date` |
| `{{LOCATION}}` | `inspection_requests.location` |
| `{{CHAINAGE}}` | `inspection_requests.chainage` |
| `{{QUANTITY}}` | `inspection_requests.quantity` |
| `{{CABLE_SIZE}}` | `inspection_requests.cable_size` |
| `{{DRAWING_NUMBER}}` | `inspection_requests.drawing_number` |
| `{{DRUM_NUMBER}}` | `inspection_requests.drum_number` |
| `{{REMARKS}}` | `inspection_requests.remarks` |
| `{{ENGINEER_NAME}}` | `profiles.full_name` (via `created_by` join) |
| `{{GPS_LAT}}` | `inspection_requests.gps_latitude` |
| `{{GPS_LNG}}` | `inspection_requests.gps_longitude` |

### 8.2 Generation Workflow

1. Desktop app queries Supabase for IRs with `status = Submitted`
2. User selects one or multiple IRs
3. python-docx loads template from `/desktop/templates/ir_template.docx`
4. Each `{{PLACEHOLDER}}` replaced using `doc.paragraphs` and run iteration
5. Saved as `.docx` to `/generated/word/{ir_number}.docx`
6. docx2pdf converts to `/generated/pdf/{ir_number}.pdf`
7. openpyxl appends a row to the Excel register
8. Supabase status updated to `Generated`

---

## 9. Database Schema

*PostgreSQL (Supabase). All tables use UUIDs as primary keys. Row Level Security is enabled on all tables.*

### 9.1 Entity Relationship Summary

```
profiles (1) ──< inspection_requests (1) ──< inspection_photos
projects (1) ──< inspection_requests
ir_types (1) ──< inspection_requests
profiles (1) ──< excel_exports
```

---

### Table: `profiles`

*Extends Supabase Auth users. Automatically created on first login via Auth trigger.*

| Column | Type | Constraints | Description |
|---|---|---|---|
| `id` | UUID | PK, DEFAULT auth.uid() | Matches Supabase Auth user ID exactly |
| `full_name` | TEXT | NOT NULL | Display name shown on generated documents |
| `email` | TEXT | NOT NULL, UNIQUE | Login email address |
| `role` | TEXT | NOT NULL, DEFAULT 'engineer' | One of: `engineer` \| `manager` \| `admin` |
| `phone` | TEXT | NULLABLE | Optional contact number |
| `created_at` | TIMESTAMPTZ | DEFAULT now() | Profile creation timestamp |
| `updated_at` | TIMESTAMPTZ | DEFAULT now() | Last profile update timestamp |

---

### Table: `projects`

*Master list of construction projects. Engineers select a project when creating an IR.*

| Column | Type | Constraints | Description |
|---|---|---|---|
| `id` | UUID | PK, DEFAULT gen_random_uuid() | Unique project identifier |
| `name` | TEXT | NOT NULL | Human-readable project name |
| `client` | TEXT | NULLABLE | Client / owner organization |
| `consultant` | TEXT | NULLABLE | Consulting engineer name |
| `contractor` | TEXT | NULLABLE | Main contractor name |
| `location` | TEXT | NULLABLE | Project site address or description |
| `is_active` | BOOLEAN | DEFAULT true | Soft-delete / archive flag |
| `created_by` | UUID | FK → profiles.id | Admin who created the project |
| `created_at` | TIMESTAMPTZ | DEFAULT now() | Creation timestamp |

---

### Table: `ir_types`

*Registry of IR types. The `current_number` field is incremented atomically via the `get_next_ir_number()` RPC.*

| Column | Type | Constraints | Description |
|---|---|---|---|
| `id` | UUID | PK, DEFAULT gen_random_uuid() | Unique IR type identifier |
| `name` | TEXT | NOT NULL | Descriptive name e.g. `Cable Laying` |
| `prefix` | TEXT | NOT NULL, UNIQUE | Short prefix used in IR numbers e.g. `CAB` |
| `current_number` | INTEGER | NOT NULL, DEFAULT 0 | Atomic counter for next IR number |
| `is_active` | BOOLEAN | DEFAULT true | Soft-delete flag |
| `created_at` | TIMESTAMPTZ | DEFAULT now() | Creation timestamp |

---

### Table: `inspection_requests`

*Core table. One row per Inspection Request. IR number is NULL for offline/draft records and assigned atomically on sync via RPC.*

| Column | Type | Constraints | Description |
|---|---|---|---|
| `id` | UUID | PK, DEFAULT gen_random_uuid() | Unique IR record identifier |
| `project_id` | UUID | FK → projects.id, NOT NULL | Associated project |
| `ir_type_id` | UUID | FK → ir_types.id, NOT NULL | IR category and prefix source |
| `ir_number` | TEXT | UNIQUE, NULLABLE | Assigned on sync e.g. `CAB-0042` |
| `inspection_date` | DATE | NOT NULL | Date of the physical inspection |
| `location` | TEXT | NOT NULL | Textual description of inspection location |
| `chainage` | TEXT | NULLABLE | Chainage or station reference (e.g. `CH 1+250`) |
| `drawing_number` | TEXT | NULLABLE | Relevant drawing or document reference |
| `cable_size` | TEXT | NULLABLE | Cable specification (e.g. `3×185mm² XLPE`) |
| `drum_number` | TEXT | NULLABLE | Cable drum or reel identifier |
| `quantity` | NUMERIC | NULLABLE | Quantity of material inspected |
| `quantity_unit` | TEXT | NULLABLE | Unit of measure e.g. `m`, `kg`, `pcs` |
| `remarks` | TEXT | NULLABLE | Additional notes or observations |
| `gps_latitude` | DOUBLE PRECISION | NULLABLE | GPS coordinate at capture time |
| `gps_longitude` | DOUBLE PRECISION | NULLABLE | GPS coordinate at capture time |
| `status` | TEXT | NOT NULL, DEFAULT 'draft' | `draft` \| `pending_sync` \| `submitted` \| `generated` \| `approved` \| `rejected` |
| `is_synced` | BOOLEAN | DEFAULT false | Sync flag for offline-first reconciliation |
| `created_by` | UUID | FK → profiles.id, NOT NULL | Engineer who created this IR |
| `created_at` | TIMESTAMPTZ | DEFAULT now() | Creation timestamp |
| `updated_at` | TIMESTAMPTZ | DEFAULT now() | Last modification timestamp |
| `deleted_at` | TIMESTAMPTZ | NULLABLE | Soft delete timestamp (null = active) |

---

### Table: `inspection_photos`

*Each IR can have multiple photos. Local URI is cleared once upload completes.*

| Column | Type | Constraints | Description |
|---|---|---|---|
| `id` | UUID | PK, DEFAULT gen_random_uuid() | Unique photo identifier |
| `inspection_request_id` | UUID | FK → inspection_requests.id, NOT NULL | Parent IR record |
| `photo_url` | TEXT | NOT NULL | Supabase Storage public or signed URL |
| `storage_path` | TEXT | NOT NULL | Internal storage path for signed URL generation |
| `is_synced` | BOOLEAN | DEFAULT false | Upload completion flag |
| `local_uri` | TEXT | NULLABLE | Temporary local file path before upload |
| `uploaded_by` | UUID | FK → profiles.id, NOT NULL | Engineer who uploaded this photo |
| `uploaded_at` | TIMESTAMPTZ | DEFAULT now() | Upload timestamp |

---

### Table: `excel_exports`

*Audit log of Excel exports run from the desktop application.*

| Column | Type | Constraints | Description |
|---|---|---|---|
| `id` | UUID | PK, DEFAULT gen_random_uuid() | Unique export log entry |
| `ir_ids` | UUID[] | NOT NULL | Array of IR IDs included in this export |
| `generated_at` | TIMESTAMPTZ | DEFAULT now() | Export timestamp |
| `generated_by` | UUID | FK → profiles.id, NOT NULL | Desktop user who ran the export |
| `file_path` | TEXT | NOT NULL | Local path to saved Excel file |
| `record_count` | INTEGER | NOT NULL | Number of IRs included |

---

## 10. Folder Structure

### 10.1 Mobile (Expo)

```
mobile/
├── app/              # Expo Router screens (login, dashboard, new-ir, edit-ir, profile)
├── components/       # Reusable React Native components
├── hooks/            # Custom hooks (useSync, useAuth, useCamera)
├── services/         # API calls to Supabase (supabaseClient.ts, irService.ts)
├── database/         # SQLite schema and query helpers (localDb.ts)
├── types/            # TypeScript interfaces and Zod schemas
├── utils/            # Formatting, validation, GPS helpers
└── assets/           # Icons, fonts, images
```

### 10.2 Desktop (Python)

```
desktop/
├── src/
│   ├── ui/           # PySide6 windows and widgets
│   ├── services/     # supabase_service.py, docx_service.py, pdf_service.py, excel_service.py
│   └── database/     # Supabase query helpers
├── templates/        # Word template files (.docx)
├── generated/
│   ├── word/         # Output .docx files
│   └── pdf/          # Output .pdf files
├── excel/            # Excel register files
├── photos/           # Downloaded inspection photos cache
└── .env              # SUPABASE_URL, SUPABASE_ANON_KEY
```

---

## 11. Development Phases

| Phase | Focus | Deliverables |
|---|---|---|
| **1** | Foundation | Auth (login/logout), project management, IR types, create IR form, Supabase integration, basic list view |
| **2** | Offline First | SQLite local storage, sync engine, photo capture, GPS capture, conflict resolution |
| **3** | Desktop App | Python PySide6 app, Word generation, PDF conversion, Excel register update, photo download |
| **4** | Discovery | Search, filter, dashboard charts, manager reports, CSV/Excel export from desktop |
| **5** | Workflow+ | Manager approval/rejection, push notifications, QR codes on IRs, analytics, multi-project support |

---

## 12. Non-Functional Requirements

| Category | Requirement |
|---|---|
| **Performance** | Mobile app cold start < 3 seconds; IR list loads < 1 second for 500 records |
| **Availability** | Offline-first: full functionality without internet after initial login |
| **Scalability** | Support 100+ concurrent users; 100,000+ IR records without query degradation |
| **Security** | Supabase RLS on all tables; anon key in mobile app; service key only in server-side |
| **Data Integrity** | Atomic IR number generation; foreign key constraints; soft deletes only |
| **Sync Reliability** | Last-write-wins using `updated_at`; manual conflict resolution available for admin |
| **Document Fidelity** | Word and PDF output must be pixel-perfect match to the approved template |
| **Auditability** | Every IR has `created_by` and `updated_at`; export log maintained in `excel_exports` |
| **Extensibility** | Modular service architecture; new IR types added via admin UI without code changes |
| **Compliance** | Passwords hashed by Supabase Auth (bcrypt); TLS in transit; photos in private bucket |

---

## 13. Future Features (Phase 5+)

- QR Code printed on every generated IR for quick scan and lookup
- Digital signature capture by engineer and manager
- Push notifications (Expo Notifications) for status changes
- Email PDF delivery to consultant / client
- WhatsApp share integration
- Analytics dashboard with chart of IR counts by type / engineer / week
- Daily and weekly automated site reports
- Material tracking module (linked to IR records)
- Equipment inspection module
- NCR (Non-Conformance Report) module
- Site diary module
- HSE daily reports
- Microsoft / Google SSO login
- Approval matrix with multi-level sign-off
