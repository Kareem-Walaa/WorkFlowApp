# Implementation Plan — Inspection Workflow Management System
## UI-First | Single MAUI Project | Windows + Android

> .NET 10 · MAUI · Supabase (existing project) · MVVM + CommunityToolkit

---

## Decisions Locked

| Decision | Choice |
|----------|--------|
| Platforms | Windows (WinUI 3) + Android only |
| Project structure | Single MAUI app + Core class library |
| Build strategy | UI-first with mock services → real Supabase wired last |
| Secrets | `appsettings.json` excluded from git (`.gitignore`) |
| Supabase | Already exists — DB schema SQL scripts run separately |
| iOS | Out of scope permanently |

---

## Build Order Overview

```
Phase 1  →  Solution Scaffold + Design System
Phase 2  →  Windows UI (all screens, mock data)
Phase 3  →  Android UI (adaptive layouts, same ViewModels)
Phase 4  →  Mock Backend Services (in-memory, no network)
Phase 5  →  Real Supabase Auth
Phase 6  →  Real Supabase Database + Storage
Phase 7  →  Offline Sync (Android SQLite queue)
Phase 8  →  Document Generation (Windows only)
Phase 9  →  Push Notifications (Android FCM)
Phase 10 →  Localization (Arabic RTL + English LTR)
```

---

## Phase 1 — Solution Scaffold & Design System

> **Goal**: Runnable shell app on both platforms with a complete design system before any real screens are built.

### 1.1 — Solution & Projects Setup
- [ ] Create `WorkFlowApp.sln`
- [ ] Create `WorkFlowApp.Core` → `dotnet new classlib -n WorkFlowApp.Core`
- [ ] Create `WorkFlowApp.App` → `dotnet new maui -n WorkFlowApp.App`
- [ ] Add project reference: `WorkFlowApp.App` → `WorkFlowApp.Core`
- [ ] Remove default iOS / macOS targets from `WorkFlowApp.App.csproj`
- [ ] Verify solution builds on Windows: `dotnet build -f net10.0-windows10.0.19041.0`
- [ ] Verify solution builds for Android: `dotnet build -f net10.0-android`

### 1.2 — NuGet Packages
- [ ] Add to `WorkFlowApp.Core`:
  - [ ] `CommunityToolkit.Mvvm`
  - [ ] `supabase-csharp`
  - [ ] `sqlite-net-pcl`
  - [ ] `SQLitePCLRaw.bundle_green`
- [ ] Add to `WorkFlowApp.App`:
  - [ ] `MiniWord` (DOCX generation — Windows)
  - [ ] `ClosedXML` (Excel export — Windows)
  - [ ] `Syncfusion.Maui.Charts` (dashboard charts)
  - [ ] `Syncfusion.Maui.Core` (required dependency)

### 1.3 — App Configuration
- [ ] Create `appsettings.json` in `WorkFlowApp.App/` with Supabase URL + anon key
- [ ] Add `appsettings.json` to `.gitignore`
- [ ] Create `appsettings.example.json` (placeholder values, committed to git)
- [ ] Wire `appsettings.json` loading in `MauiProgram.cs` via `IConfiguration`
- [ ] Create `AppConstants.cs` in Core — storage bucket names, route strings

### 1.4 — Folder Structure
- [ ] Create all empty folders per the solution structure (Models, Services, ViewModels, Views, Controls, Resources)
- [ ] Create `NavigationRoutes.cs` constants file
- [ ] Create `BaseViewModel.cs` (abstract, with `IsBusy`, `Title`, `ErrorMessage` base properties)

### 1.5 — Design System (Colors, Typography, Styles)
- [ ] Define `Colors.xaml`:
  - [ ] Primary brand color palette (deep blue/indigo family)
  - [ ] Status badge colors: Draft(#9CA3AF) · PendingSync(#F59E0B) · Submitted(#3B82F6) · Generated(#22C55E) · Approved(#14B8A6) · Rejected(#EF4444)
  - [ ] Surface / background / card colors for dark-capable theming
- [ ] Define `Typography.xaml`:
  - [ ] Import Google Font (Inter or Cairo — Arabic-compatible)
  - [ ] Define H1, H2, Body, Caption, Label styles
- [ ] Define `Controls.xaml`:
  - [ ] `PrimaryButton` style
  - [ ] `SecondaryButton` style
  - [ ] `InputField` style (Entry + Border)
  - [ ] `CardFrame` style
  - [ ] `StatusBadge` control style
- [ ] Merge all resource dictionaries in `App.xaml`
- [ ] Set app splash screen and icon assets

### 1.6 — Enums & Domain Models (Skeleton)
- [ ] `IrStatus.cs` enum: Draft, PendingSync, Submitted, Generated, Approved, Rejected
- [ ] `UserRole.cs` enum: Admin, Inspector, Viewer
- [ ] `InspectionRequest.cs` model (all 21 columns from DB schema)
- [ ] `UserProfile.cs` model
- [ ] `Project.cs` model
- [ ] `IrType.cs` model
- [ ] `Village.cs` model
- [ ] `DocumentTemplate.cs` model
- [ ] `GeneratedDocument.cs` model
- [ ] `InspectionPhoto.cs` model

### 1.7 — DI Container (Skeleton)
- [ ] `MauiProgram.cs` — register `IConfiguration`
- [ ] Register all ViewModels as `Transient`
- [ ] Scaffold `#if WINDOWS` / `#if ANDROID` platform service registration blocks (empty for now)
- [ ] Register `AppShell` and verify app launches on both platforms

---

## Phase 2 — Windows UI (All Screens)

> **Goal**: Every screen pixel-perfect on Windows with hardcoded/static mock data. No real services yet.

### 2.1 — App Shell & Navigation
- [ ] Build `AppShell.xaml` with Shell tabs:
  - [ ] Tab: Requests (InspectionListPage)
  - [ ] Tab: New Request (NewInspectionPage)
  - [ ] Tab: Dashboard (DashboardPage)
  - [ ] Tab: Admin (flyout — hidden for non-admin)
  - [ ] Tab: Settings (SettingsPage)
- [ ] Implement role-based tab visibility logic in `AppShell.xaml.cs`
- [ ] Define all shell routes in `NavigationRoutes.cs`
- [ ] Add Shell deep-link route for IR detail (used by push notifications later)

### 2.2 — Login Screen
- [ ] `LoginPage.xaml` — full-page design:
  - [ ] App logo / branding header
  - [ ] Email `Entry` field with icon
  - [ ] Password `Entry` field with show/hide toggle
  - [ ] Primary "Sign In" button with loading state
  - [ ] Error message label (red, animated slide-in)
- [ ] `LoginViewModel.cs` — `IsBusy`, `Email`, `Password`, `ErrorMessage`, `SignInCommand` (mock: any credentials → navigate to Shell)

### 2.3 — Inspection List Screen (Windows layout)
- [ ] `InspectionListPage.xaml` — desktop-optimized two-panel layout:
  - [ ] Left panel: filter sidebar (status chips, project dropdown, IR type dropdown, date range pickers)
  - [ ] Top bar: search box (IR number / village / location)
  - [ ] Main area: `CollectionView` of `IrCardView` controls
  - [ ] Each card: IR number, project, village, IR type, date, `StatusBadge`
- [ ] `StatusBadge.xaml` custom control — colored pill with status label
- [ ] `IrCardView.xaml` custom control — hover effect, selection highlight
- [ ] `InspectionListViewModel.cs` — `ObservableCollection<InspectionRequest>`, `SearchText`, `SelectedStatus`, filter commands (wired to mock data)

### 2.4 — Inspection Detail Screen (Windows)
- [ ] `InspectionDetailPage.xaml`:
  - [ ] Header: IR Number (large) + StatusBadge
  - [ ] Two-column grid: all 12 IR fields displayed as label/value pairs
  - [ ] GPS coordinates row (shown if present)
  - [ ] Photos section: horizontal `CollectionView` thumbnail gallery
  - [ ] Footer action bar:
    - [ ] "Generate Document" button (Admin only, Windows only)
    - [ ] "Download PDF" button (if generated)
- [ ] `InspectionDetailViewModel.cs` — loads from mock data by ID

### 2.5 — New Inspection Request Form (Windows)
- [ ] `NewInspectionPage.xaml` — scrollable form:
  - [ ] Section: Project Info → Project (Picker), IR Type (Picker)
  - [ ] Section: Location → Village (Picker), Location (Entry), Chainage (Entry), Route Name (Entry)
  - [ ] Section: Technical Details → Drawing Number, Cable Size, Drum Number, Quantity + Unit Picker
  - [ ] Section: Schedule → Inspection Date (DatePicker)
  - [ ] Section: Notes → multi-line `Editor`
  - [ ] Submit button with loading spinner
  - [ ] Field validation error messages inline
- [ ] `NewInspectionViewModel.cs` — all field properties, `SubmitCommand`, `ValidateCommand`, form reset

### 2.6 — Document Generation Screens (Windows only)
- [ ] `TemplatePickerPage.xaml`:
  - [ ] List of available templates (name, description, IR type badge)
  - [ ] "Already generated" warning banner
  - [ ] "Generate with this template" button
- [ ] `DocumentGenerationPage.xaml`:
  - [ ] Progress stepper: Downloading template → Generating DOCX → Converting to PDF → Uploading → Done
  - [ ] Success panel: local file paths + cloud URLs
  - [ ] "Open DOCX" / "Open PDF" buttons
- [ ] `TemplatePickerViewModel.cs` + `DocumentGenerationViewModel.cs` (mock steps, simulated progress)

### 2.7 — Dashboard Screen (Windows)
- [ ] `DashboardPage.xaml`:
  - [ ] KPI cards row (4 cards): Total Requests, Completed This Month, Pending, Active Inspectors
  - [ ] `KpiCard.xaml` custom control (icon + number + label + trend arrow)
  - [ ] Syncfusion `SfCartesianChart` — IRs by village (bar chart)
  - [ ] Syncfusion `SfCartesianChart` — Submissions last 30 days (line chart)
- [ ] `DashboardViewModel.cs` — hardcoded mock KPI data and chart series

### 2.8 — Admin Screens (Windows)
- [ ] `UserManagementPage.xaml`:
  - [ ] Data grid / collection: Name, Email, Role badge, Active status, Actions (Change Role / Deactivate)
  - [ ] "Invite User" form panel
- [ ] `ProjectManagementPage.xaml`:
  - [ ] Projects list with Active/Archived toggle
  - [ ] Add project form (name, client, consultant, contractor, location)
  - [ ] Archive button per row
- [ ] `IrTypeManagementPage.xaml`:
  - [ ] IR types table: Name, Arabic Name, Prefix, Counter (read-only), Active toggle
  - [ ] Add new IR type form

### 2.9 — Settings Screen
- [ ] `SettingsPage.xaml`:
  - [ ] Language toggle: Arabic / English (Switch or SegmentedControl)
  - [ ] Notification preferences toggle
  - [ ] User profile display: name, email, role badge
  - [ ] Sign Out button
- [ ] `SettingsViewModel.cs` — mock language toggle (no-op for now)

---

## Phase 3 — Android UI (Adaptive Layouts)

> **Goal**: All screens working on Android using the same ViewModels from Phase 2. Mobile-optimized layouts where needed.

### 3.1 — Responsive Layout Strategy
- [ ] Audit each page — identify which need a different mobile layout
- [ ] Use `OnIdiom` and `OnPlatform` for layout differences
- [ ] Configure Android `AndroidManifest.xml` permissions: INTERNET, ACCESS_FINE_LOCATION, CAMERA, READ_EXTERNAL_STORAGE

### 3.2 — Login Screen (Android)
- [ ] Verify `LoginPage.xaml` renders correctly on Android
- [ ] Adjust keyboard behavior (soft keyboard pushes layout up)
- [ ] Test landscape orientation

### 3.3 — Inspection List Screen (Android)
- [ ] Replace two-panel desktop layout with single-column mobile layout
- [ ] Move filters to a bottom sheet / modal popup
- [ ] Swipe-to-reveal actions on IR cards (optional)
- [ ] Infinite scroll / pagination for large lists

### 3.4 — New Inspection Form (Android)
- [ ] Same form fields — single column scrollable layout
- [ ] Add GPS capture button: "Capture My Location" → shows lat/lng
- [ ] Add photo attachment section:
  - [ ] "Take Photo" button (camera)
  - [ ] "Choose from Gallery" button
  - [ ] Photo thumbnail strip with delete button
- [ ] Offline mode banner when no connectivity detected

### 3.5 — Inspection Detail (Android)
- [ ] Single-column layout (stacked sections)
- [ ] Full-screen photo viewer on tap
- [ ] No "Generate Document" button on Android (COM Interop desktop-only)
- [ ] "Download PDF" → opens PDF viewer / shares file

### 3.6 — Dashboard (Android)
- [ ] Stack KPI cards vertically (2×2 grid)
- [ ] Charts render correctly on Android (verify Syncfusion Android support)
- [ ] Pull-to-refresh gesture

### 3.7 — Admin Screens (Android)
- [ ] Verify User Management, Project Management, IR Type pages are usable on mobile
- [ ] Replace data grid with card-based list where appropriate

### 3.8 — Settings (Android)
- [ ] Verify Settings page renders correctly
- [ ] Test language toggle layout direction change (RTL preview)

---

## Phase 4 — Mock Backend Services

> **Goal**: All UI interactions work end-to-end with in-memory fake data. No network calls. Enables UI testing without Supabase.

### 4.1 — Service Interfaces (Core)
- [ ] `IAuthService.cs` — SignIn, SignOut, GetCurrentUser, GetRole
- [ ] `IInspectionService.cs` — GetRequests, GetById, Submit, GetFilters
- [ ] `IProjectService.cs` — GetAll, Create, Archive
- [ ] `IIrTypeService.cs` — GetAll, Create, Toggle
- [ ] `IVillageService.cs` — GetAll
- [ ] `ITemplateService.cs` — GetAll, GetByIrType
- [ ] `IDashboardService.cs` — GetKpis, GetByVillage, GetTrend
- [ ] `IUserManagementService.cs` — GetUsers, Invite, ChangeRole, Deactivate
- [ ] `IDocumentService.cs` — Generate (Windows only)
- [ ] `IExportService.cs` — Export (Windows only)

### 4.2 — Mock Implementations
- [ ] `MockAuthService.cs` — hardcoded users: `admin@test.com / inspector@test.com / viewer@test.com` → returns correct role
- [ ] `MockInspectionService.cs` — 20 hardcoded `InspectionRequest` objects across all 6 statuses
- [ ] `MockProjectService.cs` — 3 sample projects
- [ ] `MockIrTypeService.cs` — 4 IR types (CAB, TR, JNT, CIV)
- [ ] `MockVillageService.cs` — 10 sample villages
- [ ] `MockTemplateService.cs` — 2 mock templates
- [ ] `MockDashboardService.cs` — static KPI numbers + chart series
- [ ] `MockUserManagementService.cs` — list of users with roles

### 4.3 — Wire Up Mock Services to DI
- [ ] Register all `Mock*Service` implementations in `MauiProgram.cs` (behind `#if DEBUG` flag)
- [ ] Connect all ViewModels to use injected interfaces (not concrete types)
- [ ] Verify all screens load correctly with mock data on both platforms

### 4.4 — Navigation Flows (End-to-End)
- [ ] Login → Shell (role-gated tabs)
- [ ] IR List → IR Detail (tap card)
- [ ] IR Detail → Template Picker → Document Generation (Admin/Windows)
- [ ] Settings → Sign Out → back to Login
- [ ] Deep link route: `inspection/{id}` → IR Detail

---

## Phase 5 — Real Supabase Auth

> **Goal**: Replace `MockAuthService` with real Supabase login. Session persists across app restarts.

### 5.1 — Supabase Client Setup
- [ ] Initialize `Supabase.Client` in `MauiProgram.cs` with URL + anon key from `IConfiguration`
- [ ] Register as `Singleton<Supabase.Client>`
- [ ] Verify Supabase project connectivity

### 5.2 — Auth Service Implementation
- [ ] `SupabaseAuthService.cs`:
  - [ ] `SignInAsync(email, password)` → `client.Auth.SignIn(email, password)`
  - [ ] `SignOutAsync()` → `client.Auth.SignOut()`
  - [ ] `GetCurrentSessionAsync()` → restore from `SecureStorage` on app start
  - [ ] `PersistSessionAsync()` → save JWT to `SecureStorage`
  - [ ] `GetCurrentUserRoleAsync()` → query `profiles` table for role

### 5.3 — Replace Mock Auth
- [ ] Swap `MockAuthService` → `SupabaseAuthService` in DI registration
- [ ] Test login with real Supabase credentials
- [ ] Test session persistence (close + reopen app → stays logged in)
- [ ] Test sign out clears session
- [ ] Test role-gated tabs with real admin / inspector / viewer accounts

---

## Phase 6 — Real Supabase Database & Storage

> **Goal**: All CRUD operations hit real Supabase PostgreSQL. RLS enforced.

### 6.1 — Inspection Service Implementation
- [ ] `SupabaseInspectionService.cs`:
  - [ ] `GetRequestsAsync(filters)` → query with RLS (inspectors see own, admins all)
  - [ ] `GetRequestByIdAsync(id)` → single record fetch
  - [ ] `SubmitRequestAsync(request)` → insert + call `get_next_ir_number()` RPC
  - [ ] `SubscribeToChangesAsync()` → Supabase Realtime subscription → update ObservableCollection

### 6.2 — Lookup Services (Projects, IR Types, Villages)
- [ ] `SupabaseProjectService.cs` — GetAll (active only), Create, Archive
- [ ] `SupabaseIrTypeService.cs` — GetAll (active only), Create, Toggle
- [ ] `SupabaseVillageService.cs` — GetAll
- [ ] `SupabaseTemplateService.cs` — GetAll filtered by IR type

### 6.3 — Dashboard Service Implementation
- [ ] `SupabaseDashboardService.cs`:
  - [ ] KPI queries (total, monthly, pending, active inspectors)
  - [ ] Village aggregation query
  - [ ] 30-day submission trend query

### 6.4 — User Management Service Implementation
- [ ] `SupabaseUserManagementService.cs`:
  - [ ] `GetAllUsersAsync()` → query `profiles` (admin RLS)
  - [ ] `InviteUserAsync(email)` → `client.Auth.Admin.InviteUserByEmail(email)`
  - [ ] `ChangeRoleAsync(userId, role)` → update `profiles.role`
  - [ ] `DeactivateUserAsync(userId)` → set `profiles.is_active = false`

### 6.5 — Storage Integration
- [ ] Verify `inspection-documents`, `inspection-photos`, `document-templates` buckets exist in Supabase
- [ ] Implement `StorageService.cs`:
  - [ ] `UploadFileAsync(bucket, path, bytes)` → returns public URL
  - [ ] `DownloadFileAsync(bucket, path)` → returns byte array
  - [ ] `GetSignedUrlAsync(bucket, path)` → for private buckets

### 6.6 — Replace All Mock Services
- [ ] Swap all `Mock*Service` → `Supabase*Service` in DI registration
- [ ] End-to-end test: submit IR → appears in list for other users → realtime badge update

---

## Phase 7 — Offline Sync (Android)

> **Goal**: Form entry works without internet. Auto-syncs when connectivity returns.

### 7.1 — Local SQLite Database
- [ ] `LocalDbService.cs`:
  - [ ] Create SQLite tables: `offline_inspection_requests`, `offline_photos`
  - [ ] Columns mirror `inspection_requests` + `local_uri` for photos
  - [ ] CRUD: Insert, GetPending, MarkSynced, Delete

### 7.2 — Sync Service
- [ ] `SyncService.cs`:
  - [ ] `Connectivity.Current.ConnectivityChanged` listener
  - [ ] `DrainQueueAsync()`:
    - [ ] Fetch all `pending_sync` records from SQLite
    - [ ] For each: call `get_next_ir_number()` RPC → upsert to Supabase
    - [ ] Upload queued photos → clear `local_uri`
    - [ ] Update local record as synced
  - [ ] Register as background service triggered on app foreground

### 7.3 — Offline Path in New Inspection Form
- [ ] Detect connectivity in `NewInspectionViewModel`
- [ ] Online: submit directly to Supabase (existing Phase 6 path)
- [ ] Offline: save to SQLite with `status = draft`, photos saved as local URIs
- [ ] Set `status = pending_sync` when queuing
- [ ] Show offline banner on form and list when disconnected

### 7.4 — Offline List View
- [ ] Merge SQLite offline records into IR list (shown with Draft/PendingSync badges)
- [ ] Show sync progress indicator when draining queue

---

## Phase 8 — Document Generation (Windows Only)

> **Goal**: Admin generates DOCX + PDF from desktop. Full pipeline including Supabase upload and DB record.

### 8.1 — Template Download
- [ ] `DocumentGenerationService.cs` (Windows platform service):
  - [ ] Download selected `.docx` template from `document-templates` bucket
  - [ ] Save to temp local path

### 8.2 — DOCX Generation
- [ ] Use `MiniWord` to replace all `{{PLACEHOLDER}}` tokens:
  - [ ] Map all IR fields to placeholder keys
  - [ ] Save to `Word_Output/{ir_number}.docx`

### 8.3 — PDF Conversion
- [ ] MS Word COM Interop:
  - [ ] Open DOCX in hidden Word instance
  - [ ] Export as PDF (`FileFormat = 17`) to `PDF_Output/{ir_number}.pdf`
  - [ ] Close Word, release COM objects
  - [ ] Guard with `try/finally` to prevent Word zombie processes

### 8.4 — Upload & Record
- [ ] Upload DOCX → `inspection-documents/docx/{ir_number}/{ir_number}.docx`
- [ ] Upload PDF → `inspection-documents/pdf/{ir_number}/{ir_number}.pdf`
- [ ] Insert row to `generated_documents` table
- [ ] Update IR `status` → `generated`
- [ ] Show overwrite warning if document already exists (FR-GEN-10)

### 8.5 — Export Service (Windows)
- [ ] `ExcelExportService.cs` using ClosedXML:
  - [ ] 6 predefined export query methods
  - [ ] Composable filters (project, IR type, village, date range, status)
  - [ ] Output `.xlsx` with formatted table
  - [ ] Insert row to `export_log` table after each export

---

## Phase 9 — Push Notifications (Android)

> **Goal**: Inspector receives Android push notification when their IR is generated.

### 9.1 — FCM Setup (Android)
- [ ] Add `google-services.json` to `Platforms/Android/`
- [ ] Configure FCM in `AndroidManifest.xml`
- [ ] Implement `FcmNotificationService.cs`:
  - [ ] Retrieve FCM device token on login
  - [ ] Upsert token to `notification_tokens` table (platform = 'android')

### 9.2 — Supabase Edge Function
- [ ] Write Deno Edge Function: `notify-on-generated`
  - [ ] Triggered by DB webhook on `inspection_requests.status` change to `generated`
  - [ ] Read `submitted_by` → lookup FCM token from `notification_tokens`
  - [ ] Call FCM HTTP API with notification payload (IR number, village, deep link)
- [ ] Deploy Edge Function to Supabase project

### 9.3 — Notification Handling (Android)
- [ ] Handle foreground notifications (show in-app banner)
- [ ] Handle background tap → navigate to IR detail via deep link route
- [ ] Notification preferences: respect `notifications_enabled` flag from `SettingsViewModel`

---

## Phase 10 — Localization (Arabic RTL + English LTR)

> **Goal**: Full UI in both languages. Toggle at runtime without restart.

### 10.1 — Resource Files
- [ ] `AppResources.en.resx` — all English strings (form labels, status names, error messages, nav titles)
- [ ] `AppResources.ar.resx` — Arabic translations of all strings

### 10.2 — Localization Service
- [ ] `LocalizationService.cs`:
  - [ ] `SetLanguage(lang)` → update `Thread.CurrentThread.CurrentUICulture`
  - [ ] Persist language preference to `Preferences`
  - [ ] Raise `LanguageChanged` event → ViewModels react and re-bind

### 10.3 — RTL Layout Flip
- [ ] Set `Shell.FlowDirection` binding to localization service value
- [ ] Test all pages in RTL: form alignment, chart labels, navigation back button
- [ ] Ensure Arabic number formatting for quantities/dates

### 10.4 — Generated Documents (Arabic Only)
- [ ] Confirm DOCX templates remain Arabic-only regardless of UI language (FR-L10N-04)
- [ ] Verify Arabic text shaping preserved in COM Interop PDF output

---

## Verification Plan

### Per-Phase Smoke Tests
| Phase | Test |
|-------|------|
| 1 | Solution builds on Windows + Android with no errors |
| 2 | All Windows screens render with mock data; no layout overflows |
| 3 | All Android screens render; GPS/camera buttons visible |
| 4 | Login → all screens navigable; all mock data loads |
| 5 | Real Supabase login works; session survives app restart |
| 6 | Submit IR → appears in realtime for another logged-in user |
| 7 | Submit in airplane mode → reconnect → auto-syncs → IR number assigned |
| 8 | Admin generates DOCX + PDF → files appear in Supabase Storage |
| 9 | Generate doc on desktop → Android inspector gets FCM push notification |
| 10 | Toggle language → entire UI switches; RTL layout correct |
