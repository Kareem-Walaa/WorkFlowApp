# Codebase Structure Analysis — Python Desktop App

> **Project Root**: `DesktopApp/`
> **Language**: Python 3.x
> **UI Framework**: CustomTkinter (ctk)
> **Backend**: Supabase (PostgreSQL)

---

## Directory Structure

```
DesktopApp/
├── .venv/                        # Python virtual environment (not committed)
├── Main/
│   ├── __pycache__/              # Compiled Python bytecode cache
│   ├── main.py                   # ENTIRE application — single monolithic file (621 lines)
│   └── README.md                 # Placeholder ("Hello World Python Project")
├── PDF_Output/                   # Generated PDF files written here at runtime
├── Word_Output/                  # Generated DOCX files written here at runtime
├── FORM.docx                     # Arabic Word template with placeholder tokens
├── LOG.xlsx                      # Local Excel workbook for logging generated documents
└── requirements.txt              # Python package dependencies
```

---

## Dependencies (`requirements.txt`)

| Package | Purpose |
|---------|---------|
| `python-docx` | Load and modify the `FORM.docx` Word template |
| `pywin32` | Windows-only COM automation to launch MS Word for DOCX → PDF conversion |
| `Pillow` | Fallback PDF renderer (plain text only, no Arabic shaping) |
| `customtkinter` | Modern-looking Tkinter GUI framework for the desktop window |
| `openpyxl` | Read/write `LOG.xlsx` workbook and manage the named Excel table |
| `supabase` | Python client for Supabase REST API calls |

---

## `main.py` — Module Breakdown (621 lines, single file)

### Section 1 — Configuration (Lines 16–34)
```
ROOT_DIR          → Resolved from __file__, points to DesktopApp/
TEMPLATE_PATH     → DesktopApp/FORM.docx
WORD_OUTPUT_DIR   → DesktopApp/Word_Output/
PDF_OUTPUT_DIR    → DesktopApp/PDF_Output/
LOG_PATH          → DesktopApp/LOG.xlsx
SUPABASE_URL      → Hardcoded (public project URL)
SUPABASE_KEY      → Hardcoded (publishable/anon key — acceptable for anon read)
```

**⚠️ Issue**: Credentials are hardcoded in the source file. In the new system these
should be stored in environment variables or a secure secrets store.

---

### Section 2 — Supabase Client (Lines 27–34)
- Lazy-initialized singleton pattern using a global `_supabase_client` variable.
- Function: `get_supabase_client() -> Client`

---

### Section 3 — Helper Functions (Lines 37–153)

#### `get_request_doc_number(request: dict) -> int`
- Extracts the numeric `id` field from a request dictionary.
- Validates that the ID is numeric.

#### `fetch_inspection_requests() -> list[dict]`
- Calls `client.table("inspection_requests").select("*").execute()`.
- Returns all rows from the `inspection_requests` table with no filtering.
- **⚠️ Issue**: No status filtering (fetches ALL requests, not just pending ones).
- **⚠️ Issue**: No authentication — currently open to anyone with the anon key.

#### `log_to_excel(doc_number, village, work_type, route_name, quantity, inspection_date, submitted_by, generated_at) -> None`
- Opens `LOG.xlsx` using openpyxl.
- Finds the named Excel table called `"LOG"` on the `"LOG"` sheet.
- Parses the table's current range reference (e.g. `A1:H10`).
- Appends a new row and expands the table range.
- Auto-adjusts column widths.
- **Columns logged (8 total)**: `DOC_NUMBER`, `VILLAGE`, `WORK_TYPE`, `ROUTE_NAME`,
  `QUANTITY`, `INSPECTION_DATE`, `SUBMITTED_BY`, `GENERATED_AT`.

#### `is_doc_number_logged(doc_number: int) -> bool`
- Opens `LOG.xlsx` in read-only mode.
- Scans column A for a matching doc number.
- Prevents duplicate log entries for the same document.

---

### Section 4 — Document Generation (Lines 155–378)

#### `replace_text_in_paragraph(paragraph, replacements)`
- Joins all runs in a paragraph into one string.
- Applies all placeholder substitutions.
- Writes the result to the first run and clears the rest (preserves run-level formatting).

#### `replace_text_in_block(block, replacements)`
- Recursively processes paragraphs and nested tables within a block.

#### `replace_text_in_document(document, replacements)`
- Applies `replace_text_in_block` to:
  - The document body.
  - Every section's header and footer.

#### `_convert_with_word(docx_path, pdf_path) -> bool`
- Uses `pythoncom` + `win32com.client` to dispatch a hidden MS Word process.
- Opens the DOCX, saves it as PDF (FileFormat=17), then closes Word.
- Initialises a COM apartment per thread (`CoInitialize` / `CoUninitialize`).
- Returns `True` on success, `False` if `pywin32` is not installed.

#### `build_pdf_from_docx(docx_path, pdf_path) -> None`
- Tries `_convert_with_word` first.
- Falls back to a plain Pillow-based text renderer if Word is not available.
- **⚠️ Issue**: The Pillow fallback has NO Arabic text shaping. It is explicitly noted
  in code comments as producing incorrect output for Arabic content.

#### `generate_document_from_request(request: dict) -> tuple[Path, Path, int]`
- Orchestrates the full generation pipeline:
  1. Ensures output directories exist.
  2. Validates the template file exists.
  3. Formats quantity (removes trailing `.0`) and inspection date strings.
  4. Builds the replacements dictionary:
     ```
     {{DOC_NUMBER}}      → request.id
     {{VILLAGE}}         → request.village
     {{WORK_TYPE}}       → request.work_type
     {{ROUTE_NAME}}      → request.route_name
     {{QUANTITY}}        → formatted quantity
     {{INSPECTION_DATE}} → request.inspection_date
     {{SUBMITTED_BY}}    → request.submitted_by
     ```
  5. Loads, fills, and saves the DOCX file.
  6. Converts DOCX to PDF.
  7. Logs to Excel (if not already logged).
  8. Returns `(word_path, pdf_path, doc_number)`.

---

### Section 5 — GUI (Lines 382–621)

#### `class DocumentApp(ctk.CTk)` — Main Window

**Layout** (Grid):
```
Row 0  → Header (title + subtitle label)
Row 1  → Fetch Button ("↻ Fetch Requests from Supabase")
Row 2  → Scrollable Requests List (each item is a CTkFrame card)
Row 3  → Selected Request Detail (read-only CTkTextbox)
Row 4  → Generate Button ("Generate Document for Selected Request")
Row 5  → Status Bar (CTkLabel bound to status_var StringVar)
```

**State Variables**:
- `self.status_var`: `ctk.StringVar` — drives the status label.
- `self.selected_request`: `dict | None` — currently selected inspection request.
- `self.requests`: `list[dict]` — all fetched requests from Supabase.

**Key Methods**:

| Method | Responsibility |
|--------|---------------|
| `_build_ui()` | Constructs all UI widgets in the main window |
| `_set_busy(busy)` | Toggles fetch/generate button disabled states during async operations |
| `_render_requests_list()` | Clears and re-renders the scrollable list of request cards |
| `_select_request(request)` | Sets `selected_request`, populates detail textbox, enables generate button |
| `on_fetch()` | Spawns a background thread calling `fetch_inspection_requests()` |
| `_on_fetch_success(data)` | Updates `self.requests` and re-renders the list |
| `_on_fetch_error(message)` | Clears list, updates status bar with error message |
| `on_generate()` | Spawns a background thread calling `generate_document_from_request()` |
| `_on_generate_success(...)` | Updates status bar with file paths |
| `_on_generate_error(message)` | Updates status bar with error message |

**Threading Model**:
- Supabase fetches and document generation both run in background `daemon` threads.
- GUI updates are dispatched back to the main thread using `self.after(0, callback)`.

---

## Data Model (Implied from Supabase calls)

The `inspection_requests` table is fetched with `SELECT *`. Columns inferred from usage:

| Column | Type | Source |
|--------|------|--------|
| `id` | integer (or numeric string) | Primary key, used as `DOC_NUMBER` |
| `village` | text | Used in template and log |
| `work_type` | text | Used in template and log |
| `route_name` | text | Used in template and log |
| `quantity` | numeric (float/text) | Formatted before use |
| `inspection_date` | date / text | Used in template and log |
| `submitted_by` | text | Name of submitter |
| `created_at` | timestamp | Displayed in detail view only |
| `updated_at` | timestamp | Present in docstring, not used in code |

---

## Known Issues / Technical Debt

| # | Issue | Severity | Location |
|---|-------|----------|----------|
| 1 | Supabase credentials hardcoded in source | High | Line 24–25 |
| 2 | All logic in a single 621-line monolithic file | High | `main.py` |
| 3 | No authentication — any user with the anon key can call APIs | High | `fetch_inspection_requests` |
| 4 | Pillow fallback PDF renderer breaks Arabic text completely | High | `build_pdf_from_docx` |
| 5 | No status filtering on fetch (shows all requests, not just pending) | Medium | `fetch_inspection_requests` |
| 6 | No error recovery if `FORM.docx` or `LOG.xlsx` are missing | Medium | `generate_document_from_request` |
| 7 | No duplicate document prevention at the UI level | Low | `on_generate` |
| 8 | `README.md` is a placeholder ("Hello World Python Project") | Low | `Main/README.md` |
