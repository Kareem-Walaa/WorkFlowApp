# Project Architecture — Inspection Workflow Management System

> Based on PRD v1.2 | Database Schema v1.2 | Legacy Codebase Analysis

---

## 1. High-Level Architecture Overview

```
┌─────────────────────────────────────────────────────────────────┐
│                        .NET MAUI Solution                       │
│                                                                 │
│  ┌──────────────┐    ┌──────────────┐    ┌──────────────────┐  │
│  │  Mobile App  │    │ Desktop App  │    │   Shared Core    │  │
│  │ (Android/iOS)│    │  (Windows)   │    │  (Class Library) │  │
│  └──────────────┘    └──────────────┘    └──────────────────┘  │
│         │                   │                      │            │
│         └───────────────────┴──────────────────────┘            │
│                             │                                   │
└─────────────────────────────┼───────────────────────────────────┘
                              │ REST / Realtime / RPC / Storage
                    ┌─────────▼──────────┐
                    │     Supabase        │
                    │  ┌──────────────┐  │
                    │  │  PostgreSQL  │  │
                    │  │  + RLS       │  │
                    │  ├──────────────┤  │
                    │  │  Auth (JWT)  │  │
                    │  ├──────────────┤  │
                    │  │  Storage     │  │
                    │  ├──────────────┤  │
                    │  │  Realtime    │  │
                    │  ├──────────────┤  │
                    │  │ Edge Functions│  │
                    │  └──────────────┘  │
                    └────────────────────┘
                              │
                    ┌─────────▼──────────┐
                    │  FCM / APNs         │
                    │  (Push Provider)    │
                    └────────────────────┘
```

---

## 2. Solution Structure (Projects)

```
WorkFlowApp.sln
│
├── src/
│   ├── WorkFlowApp.Core/               # Shared Class Library (.NET Standard)
│   │   ├── Models/                     # POCO domain models
│   │   ├── Services/                   # Business logic interfaces + implementations
│   │   ├── Repositories/              # Data access layer (Supabase client wrappers)
│   │   ├── ViewModels/                # MVVM ViewModels (CommunityToolkit.Mvvm)
│   │   ├── Helpers/                   # IR number, date formatting, localization utils
│   │   └── Constants/                 # Status enums, role constants, config keys
│   │
│   ├── WorkFlowApp.Mobile/            # .NET MAUI (Android + iOS target)
│   │   ├── Views/                     # XAML Pages (mobile-optimized)
│   │   ├── Controls/                  # Mobile-specific custom controls
│   │   ├── Services/                  # GPS, Camera, Push Token (platform-specific)
│   │   ├── Platforms/
│   │   │   ├── Android/               # FCM integration, AndroidManifest
│   │   │   └── iOS/                   # APNs integration, Info.plist
│   │   └── MauiProgram.cs            # DI container, service registration
│   │
│   ├── WorkFlowApp.Desktop/           # .NET MAUI (Windows / WinUI 3 target)
│   │   ├── Views/                     # XAML Pages (desktop-optimized layout)
│   │   ├── Controls/                  # Desktop-specific custom controls
│   │   ├── Services/                  # COM Interop, ClosedXML export, local file I/O
│   │   ├── Platforms/Windows/         # Windows-specific entry point, permissions
│   │   └── MauiProgram.cs            # DI container, service registration
│   │
│   └── WorkFlowApp.Shared/            # .NET MAUI shared resources
│       ├── Resources/
│       │   ├── Strings/               # ar.resx + en.resx (localization)
│       │   ├── Styles/                # Global XAML styles, themes
│       │   └── Images/                # App icons, logos
│       └── Controls/                  # Truly cross-platform custom controls
│
├── tests/
│   ├── WorkFlowApp.Core.Tests/        # xUnit unit tests for services & ViewModels
│   └── WorkFlowApp.Integration.Tests/ # Supabase integration tests
│
└── tools/
    └── migrations/                    # SQL migration scripts (Supabase)
```

---

## 3. Architecture Pattern: MVVM + Clean Architecture Layers

```
┌─────────────────────────────────────────────────────────┐
│  PRESENTATION LAYER                                     │
│  Views (XAML) ◄──── ViewModels (CommunityToolkit.Mvvm) │
│  Bindings, Commands, ObservableProperties               │
└────────────────────────┬────────────────────────────────┘
                         │ interfaces
┌────────────────────────▼────────────────────────────────┐
│  APPLICATION / DOMAIN LAYER (WorkFlowApp.Core)          │
│  Services (IInspectionService, IDocumentService, ...)   │
│  Domain Models, Business Rules, Validation              │
└────────────────────────┬────────────────────────────────┘
                         │ interfaces
┌────────────────────────▼────────────────────────────────┐
│  INFRASTRUCTURE LAYER                                   │
│  Repositories (Supabase client calls)                   │
│  Platform Services (GPS, Camera, COM Interop, ClosedXML)│
│  Local SQLite (offline queue)                           │
└─────────────────────────────────────────────────────────┘
```

---

## 4. Key Architectural Decisions

### 4.1 Offline-First Strategy

The most complex aspect of this system. Two-layer approach:

```
Mobile Form Submission
        │
        ├─ Online  ──► Supabase RPC: get_next_ir_number()
        │              Status: draft → submitted
        │              GPS captured, photos uploaded
        │
        └─ Offline ──► SQLite local queue (status = draft)
                       Photos stored as local URIs
                       BackgroundService polls connectivity
                       On reconnect: sync queue → RPC → status = pending_sync → submitted
```

**Implementation**: Use `sqlite-net-pcl` as the local offline store. A `SyncService` runs as a background job to drain the queue when connectivity is restored.

**Key Rule**: `ir_number` is always `NULL` locally. It is **only** assigned by the PostgreSQL RPC `get_next_ir_number()` — never locally. This guarantees uniqueness.

---

### 4.2 Document Generation (Desktop Only)

```
Admin selects IR (status = submitted)
        │
        ▼
Template Selection Dialog
(filtered by ir_type_id)
        │
        ▼
Download .docx template from Supabase Storage
        │
        ▼
MiniWord: replace {{PLACEHOLDER}} tokens
        │
        ▼
Save DOCX to Word_Output/{ir_number}.docx
        │
        ▼
MS Word COM Interop → PDF_Output/{ir_number}.pdf
(preserves Arabic text shaping + RTL)
        │
        ▼
Upload both files → Supabase Storage
        │
        ▼
Insert row → generated_documents table
Update IR status → "generated"
        │
        ▼
Supabase Edge Function triggers
Push Notification → FCM/APNs → Inspector device
```

> [!IMPORTANT]
> COM Interop is **Windows Desktop only**. Never called from Mobile. This code lives exclusively in `WorkFlowApp.Desktop/Services/DocumentGenerationService.cs`.

---

### 4.3 Real-Time Updates

Supabase Realtime subscriptions push live status updates to all connected clients:

```csharp
// Example Realtime subscription in InspectionListViewModel
_supabase.From<InspectionRequest>()
    .On(ListenType.All, (_, changed, _) => {
        MainThread.BeginInvokeOnMainThread(() => RefreshItem(changed));
    });
```

This handles FR-LIST-06 (live status badge updates) and FR-DASH-04 (auto-refreshing dashboard).

---

### 4.4 Push Notifications Architecture

```
Admin generates document (Desktop)
        │
        ▼
Supabase DB Trigger on inspection_requests.status = 'generated'
        │
        ▼
Supabase Edge Function (Deno)
    ├── Reads inspector's FCM/APNs token from notification_tokens
    └── Calls FCM API (Android) or APNs (iOS)
        │
        ▼
Device receives notification with deep link to IR detail
```

---

### 4.5 Row Level Security (Enforced at DB)

Security is enforced at the **database level** via RLS policies — not just in the app layer. This means even if the client bypasses validation, the database rejects unauthorized access.

| Role | Can Read IRs | Can Insert IRs | Can Generate Docs |
|------|-------------|----------------|-------------------|
| `admin` | All | Yes | Yes |
| `inspector` | Own only | Yes (own) | No |
| `viewer` | All | No | No |

---

## 5. Core Services & Interfaces

### WorkFlowApp.Core/Services/

```
IAuthService
    ├── SignInAsync(email, password)
    ├── SignOutAsync()
    ├── GetCurrentUserAsync()
    └── PersistSessionAsync()

IInspectionService
    ├── GetRequestsAsync(filters)
    ├── GetRequestByIdAsync(id)
    ├── SubmitRequestAsync(request)    ← Online: calls RPC immediately
    ├── QueueOfflineRequestAsync(request)  ← Offline: saves to SQLite
    └── SyncPendingRequestsAsync()    ← Drains offline queue

IDocumentService  (Desktop only — injected only in Desktop MauiProgram.cs)
    ├── GetTemplatesForTypeAsync(irTypeId)
    ├── GenerateDocumentAsync(request, template)
    ├── UploadGeneratedDocumentAsync(docxPath, pdfPath, requestId)
    └── UpdateRequestStatusAsync(requestId, status)

IExportService  (Desktop only)
    ├── ExportToExcelAsync(query, filters)
    └── ExportToCsvAsync(query, filters)

INotificationService
    ├── RegisterDeviceTokenAsync(token, platform)
    └── UpdateNotificationPreferenceAsync(enabled)

IDashboardService
    ├── GetKpiSummaryAsync()
    ├── GetRequestsByVillageAsync()
    └── GetSubmissionTrendAsync(days)

IUserManagementService  (Admin only)
    ├── GetAllUsersAsync()
    ├── InviteUserAsync(email)
    ├── ChangeUserRoleAsync(userId, role)
    └── DeactivateUserAsync(userId)

ILocalizationService
    ├── SetLanguage(language)
    └── GetCurrentLanguage()
```

---

## 6. ViewModels (One per Screen)

```
Authentication:
  └── LoginViewModel

Inspection Requests:
  ├── InspectionListViewModel     ← Search, filter, real-time updates
  ├── InspectionDetailViewModel   ← View all fields + photos
  └── NewInspectionViewModel      ← Form with offline-first submission

Document Generation (Desktop):
  ├── TemplatePickerViewModel
  └── DocumentGenerationViewModel

Dashboard:
  └── DashboardViewModel

User Management (Admin):
  └── UserManagementViewModel

Settings:
  └── SettingsViewModel           ← Language toggle, notification prefs

Admin:
  ├── ProjectManagementViewModel
  ├── IrTypeManagementViewModel
  └── TemplateManagementViewModel
```

---

## 7. Data Models (Domain Layer)

```csharp
// Mirror the DB schema, but as C# POCOs
public class InspectionRequest
{
    public Guid Id { get; set; }
    public string? IrNumber { get; set; }           // NULL if offline/draft
    public Guid ProjectId { get; set; }
    public Guid IrTypeId { get; set; }
    public string Village { get; set; }
    public string Location { get; set; }
    public string? Chainage { get; set; }
    public string? RouteName { get; set; }
    public string? DrawingNumber { get; set; }
    public string? CableSize { get; set; }
    public string? DrumNumber { get; set; }
    public decimal? Quantity { get; set; }
    public string? QuantityUnit { get; set; }
    public DateOnly InspectionDate { get; set; }
    public Guid SubmittedBy { get; set; }
    public IrStatus Status { get; set; }            // Enum
    public double? GpsLatitude { get; set; }
    public double? GpsLongitude { get; set; }
    public bool IsSynced { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public enum IrStatus
{
    Draft,
    PendingSync,
    Submitted,
    Generated,
    Approved,
    Rejected
}
```

---

## 8. Navigation Architecture

Use Shell navigation (`.NET MAUI Shell`) with separate `AppShell.xaml` definitions per platform:

```
AppShell
├── // Tab: Requests
│   ├── InspectionListPage
│   │   └── InspectionDetailPage (push navigation)
│   │       └── DocumentGenerationPage (Desktop only, pushes from detail)
│   └── NewInspectionPage
│
├── // Tab: Dashboard
│   └── DashboardPage
│
├── // Tab: Admin (Admin role only — hidden for inspector/viewer)
│   ├── UserManagementPage
│   ├── ProjectManagementPage
│   ├── IrTypeManagementPage
│   └── TemplateManagementPage
│
└── // Tab: Settings
    └── SettingsPage
```

Shell-based deep linking handles push notification navigation.

---

## 9. Dependency Injection Setup

```csharp
// MauiProgram.cs (Core — shared registrations)
builder.Services.AddSingleton<ISupabaseClient>(sp => new SupabaseClient(url, key));
builder.Services.AddSingleton<IAuthService, SupabaseAuthService>();
builder.Services.AddSingleton<IInspectionService, InspectionService>();
builder.Services.AddSingleton<ISyncService, SyncService>();
builder.Services.AddSingleton<IDashboardService, DashboardService>();
builder.Services.AddTransient<LoginViewModel>();
builder.Services.AddTransient<InspectionListViewModel>();
// ...

// Desktop-only (WorkFlowApp.Desktop/MauiProgram.cs)
builder.Services.AddSingleton<IDocumentService, DocumentGenerationService>();
builder.Services.AddSingleton<IExportService, ExcelExportService>();

// Mobile-only (WorkFlowApp.Mobile/MauiProgram.cs)
builder.Services.AddSingleton<IGpsService, GpsService>();
builder.Services.AddSingleton<ICameraService, CameraService>();
```

---

## 10. Technology Stack (Mapped to PRD §9)

| Layer | Technology | Used In |
|-------|-----------|---------|
| UI Framework | .NET MAUI + XAML | Both |
| Architecture | MVVM + CommunityToolkit.Mvvm | Both |
| Auth | Supabase Auth (JWT) | Both |
| Database | Supabase (PostgreSQL + RLS + RPC) | Both |
| Real-time | Supabase Realtime | Both |
| Offline store | SQLite (`sqlite-net-pcl`) | Mobile |
| DOCX generation | MiniWord | Desktop |
| PDF generation | MS Word COM Interop | Desktop |
| Charts | Syncfusion.Maui.Charts | Both |
| Excel export | ClosedXML | Desktop |
| Storage | Supabase Storage | Both |
| Push notifications | Supabase Edge Functions + FCM/APNs | Both |
| Localization | .NET RESX resources (ar/en) | Both |

---

## 11. Recommended Implementation Phases

### Phase 1 — Core Foundation (Weeks 1–3)
- [ ] Set up MAUI solution with Core + Desktop + Mobile projects
- [ ] Supabase project setup, run DB schema SQL scripts
- [ ] Auth flow: Login, session persistence, role-based Shell routing
- [ ] Domain models, repositories, DI setup

### Phase 2 — Inspection Request MVP (Weeks 4–6)
- [ ] New IR form (both platforms) — online path first
- [ ] IR list with search, filter, status badges
- [ ] IR detail view with all fields
- [ ] Realtime status updates via Supabase Realtime

### Phase 3 — Offline Support (Weeks 7–8)
- [ ] SQLite offline queue
- [ ] `SyncService` background sync
- [ ] Photo capture and upload (mobile)
- [ ] GPS coordinates capture

### Phase 4 — Document Generation (Weeks 9–10)
- [ ] Template management + Supabase Storage integration
- [ ] MiniWord placeholder replacement
- [ ] Word COM Interop PDF conversion
- [ ] Upload to Supabase Storage, update DB, trigger notification

### Phase 5 — Admin Features (Weeks 11–12)
- [ ] Dashboard with KPI cards and charts (Syncfusion)
- [ ] User management (invite, role change, deactivate)
- [ ] Export module (ClosedXML — Excel/CSV)
- [ ] Push notifications (Edge Functions + FCM/APNs)

### Phase 6 — Localization & Polish (Week 13)
- [ ] Arabic RTL + English LTR full support
- [ ] Language toggle (no restart needed)
- [ ] Performance testing (500 records < 1s)
- [ ] Security audit (RLS policies, JWT validation)

---

## 12. Critical Risk Areas & Mitigations

| Risk | Mitigation |
|------|-----------|
| Arabic text in generated PDFs | Use MS Word COM Interop only — no fallback renderer on desktop |
| Offline IR number uniqueness | NEVER generate IR numbers locally — always via Supabase RPC on sync |
| Concurrent number generation | PostgreSQL `FOR UPDATE` lock in `get_next_ir_number()` RPC ensures atomicity |
| Offline photo storage | Store as local file URI in SQLite; upload + clear `local_uri` on sync |
| MAUI COM Interop on Desktop | Gate `IDocumentService` registration to Desktop project only via DI |
| RLS bypass | All sensitive ops validated at DB level; client-side role checks are UX-only |
