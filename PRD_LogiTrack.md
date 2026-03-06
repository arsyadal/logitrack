# PRD — LogiTrack: Import/Export Parts Management System
> **Dokumen ini ditulis untuk dieksekusi oleh AI Coding Agent (Claude Code).**
> Ikuti setiap instruksi secara berurutan. Jangan skip langkah. Jangan buat file di luar struktur yang ditentukan.
> **PRIORITAS:** Tandai setiap fitur dengan [MVP] atau [POST-MVP]. Selesaikan semua [MVP] dulu sebelum mengerjakan [POST-MVP].

---

## METADATA

```
Project Name : LogiTrack — Import/Export Parts Management System
Tech Stack   : ASP.NET Core MVC + Web API + SignalR + SQL Server + EF Core + Tabler
Architecture : Clean Architecture (4 layer)
Pattern      : Repository Pattern + Dependency Injection + Service Layer
Language     : C# (.NET 8)
Database     : SQL Server (LocalDB untuk development)
Auth         : ASP.NET Core Identity + JWT (untuk API)
Real-time    : SignalR
UI           : Razor Views + Bootstrap 5 + DataTables.js
Logging      : Serilog (Console + File)
Docs         : Swagger (API only)
Context      : Sistem logistik untuk vendor otomotif (Toyota) — mengelola 
               shipment part import dari luar negeri dan export ke pabrik
```

---

## INSTRUKSI UNTUK AGENT

1. Buat semua file sesuai struktur folder di Section 2
2. Gunakan **async/await** di semua method repository dan service
3. Gunakan **Dependency Injection** — tidak boleh ada `new ServiceName()` di controller
4. Semua akses database melalui **Repository** — tidak boleh ada DbContext di controller
5. Semua logika bisnis ada di **Service layer** — controller hanya memanggil service
6. Gunakan **Stored Procedure** untuk: update status shipment, generate laporan dokumen
7. Gunakan **SignalR Hub** untuk broadcast perubahan status shipment secara real-time
8. Setiap method yang bisa gagal harus menggunakan **try-catch** dan return ServiceResult<T>
9. Buat **seed data** minimal: 3 supplier, 3 buyer, 5 shipment, 10 part item, dokumen sample
10. Buat file `README.md` di root dengan instruksi setup lengkap
11. **Kerjakan fitur [MVP] terlebih dahulu** sampai aplikasi bisa dijalankan end-to-end
12. Setelah semua [MVP] selesai, lanjutkan ke fitur [POST-MVP]

---

## SECTION 1 — DOMAIN & BUSINESS RULES

### Konteks Bisnis

```
Sistem ini digunakan oleh vendor otomotif (konteks: Toyota) untuk mengelola:
- IMPORT : Part datang dari supplier luar negeri (Jepang, China, dll) → masuk ke gudang
- EXPORT : Part dikirim dari gudang → ke pabrik perakitan (Toyota Manufacturing)

Alur Import:
  Purchase Order dibuat → Supplier kirim barang → Shipment dibuat → 
  Dokumen upload (Invoice, Packing List, Bill of Lading) → 
  Part tiba di pelabuhan → Customs clearance → Masuk gudang → Completed

Alur Export:
  Delivery Order dibuat → Part diambil dari stok gudang → 
  Shipment ke pabrik dibuat → Dokumen upload (Delivery Note, Packing List) → 
  Part tiba di pabrik → Confirmed by receiver → Completed
```

### Business Rules Wajib

```
BR-01: Nomor shipment di-generate otomatis
       Import : "IMP-" + YYYY + MM + 4 digit sequence (contoh: IMP-202603-0001)
       Export : "EXP-" + YYYY + MM + 4 digit sequence (contoh: EXP-202603-0001)

BR-02: Status shipment IMPORT (urutan wajib):
       Draft → Confirmed → In Transit → Arrived at Port → 
       Customs Clearance → Warehouse Received → Completed

BR-03: Status shipment EXPORT (urutan wajib):
       Draft → Confirmed → Dispatched → In Transit → 
       Delivered → Confirmed by Receiver → Completed

BR-04: Status hanya bisa maju ke tahap berikutnya, tidak bisa mundur
BR-05: Setiap perubahan status wajib dicatat di tabel ShipmentStatusLogs dengan timestamp dan user
BR-06: Shipment tidak bisa dihapus jika status sudah melewati Draft
BR-07: Saat status berubah, SignalR broadcast ke semua client yang sedang buka halaman tracking
BR-08: Dokumen wajib diupload sebelum status bisa maju ke tahap berikutnya:
       - Import: Invoice + Packing List wajib ada sebelum status "In Transit"
       - Export: Delivery Note wajib ada sebelum status "Dispatched"
BR-09: Total weight dan total value di-kalkulasi otomatis dari sum item-item di shipment
```

---

## SECTION 2 — STRUKTUR FOLDER

Buat solution dan folder persis seperti di bawah ini:

```
LogiTrack/
├── LogiTrack.sln
│
├── LogiTrack.Domain/                         # Class Library
│   ├── Entities/
│   │   ├── Shipment.cs
│   │   ├── ShipmentItem.cs
│   │   ├── ShipmentDocument.cs
│   │   ├── ShipmentStatusLog.cs
│   │   ├── Part.cs
│   │   ├── Supplier.cs
│   │   └── Buyer.cs
│   ├── Enums/
│   │   ├── ShipmentType.cs          # Import, Export
│   │   ├── ImportStatus.cs
│   │   ├── ExportStatus.cs
│   │   └── DocumentType.cs
│   └── Common/
│       ├── BaseEntity.cs
│       └── ServiceResult.cs
│
├── LogiTrack.Application/                    # Class Library
│   ├── Interfaces/
│   │   ├── IShipmentRepository.cs
│   │   ├── IShipmentItemRepository.cs
│   │   ├── IShipmentDocumentRepository.cs
│   │   ├── IPartRepository.cs
│   │   ├── ISupplierRepository.cs
│   │   └── IBuyerRepository.cs
│   ├── Services/
│   │   ├── ShipmentService.cs
│   │   ├── DocumentService.cs
│   │   ├── PartService.cs
│   │   └── DashboardService.cs
│   └── DTOs/
│       ├── ShipmentDto.cs
│       ├── ShipmentItemDto.cs
│       ├── DocumentDto.cs
│       └── DashboardDto.cs
│
├── LogiTrack.Infrastructure/                 # Class Library
│   ├── Data/
│   │   ├── AppDbContext.cs
│   │   └── SeedData.cs
│   ├── Repositories/
│   │   ├── ShipmentRepository.cs
│   │   ├── ShipmentItemRepository.cs
│   │   ├── ShipmentDocumentRepository.cs
│   │   ├── PartRepository.cs
│   │   ├── SupplierRepository.cs
│   │   └── BuyerRepository.cs
│   └── Migrations/
│
├── LogiTrack.Web/                            # ASP.NET Core MVC
│   ├── Controllers/
│   │   ├── HomeController.cs
│   │   ├── ShipmentController.cs
│   │   ├── DocumentController.cs
│   │   ├── PartController.cs
│   │   └── MasterDataController.cs
│   ├── Hubs/
│   │   └── ShipmentHub.cs
│   ├── Views/
│   │   ├── Home/
│   │   │   └── Index.cshtml                 # Dashboard
│   │   ├── Shipment/
│   │   │   ├── Index.cshtml                 # List semua shipment
│   │   │   ├── Create.cshtml                # Form buat shipment baru
│   │   │   ├── Detail.cshtml                # Detail + tracking timeline + dokumen
│   │   │   └── UpdateStatus.cshtml          # Form update status
│   │   ├── Document/
│   │   │   └── Upload.cshtml                # Upload dokumen ke shipment
│   │   ├── Part/
│   │   │   ├── Index.cshtml
│   │   │   └── Create.cshtml
│   │   ├── MasterData/
│   │   │   ├── Suppliers.cshtml
│   │   │   └── Buyers.cshtml
│   │   └── Shared/
│   │       ├── _Layout.cshtml
│   │       └── _StatusTimeline.cshtml       # Partial view untuk timeline status
│   ├── wwwroot/
│   │   ├── css/
│   │   │   └── site.css
│   │   ├── js/
│   │   │   ├── signalr-client.js
│   │   │   └── shipment.js
│   │   └── uploads/                         # Folder untuk file dokumen
│   └── Program.cs
│
├── LogiTrack.API/                            # ASP.NET Core Web API
│   ├── Controllers/
│   │   ├── AuthController.cs
│   │   ├── ShipmentsApiController.cs
│   │   ├── DocumentsApiController.cs
│   │   └── TrackingApiController.cs
│   └── Program.cs
│
└── README.md
```

---

## SECTION 3 — ENTITIES (Domain Layer)

### 3.1 BaseEntity.cs
```csharp
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public bool IsDeleted { get; set; } = false;
}
```

### 3.2 Shipment.cs
```csharp
// Properties:
//   Id, ShipmentNumber (generated), ShipmentType (enum: Import/Export)
//   SupplierId (nullable, untuk import), BuyerId (nullable, untuk export)
//   OriginCountry, DestinationCountry
//   ImportStatus (enum, nullable), ExportStatus (enum, nullable)
//   ETD (Estimated Time Departure), ETA (Estimated Time Arrival)
//   ActualArrival (DateTime?, diisi saat Arrived)
//   TotalWeight (decimal, calculated), TotalValue (decimal, calculated)
//   Currency (string, default "USD"), Notes
//
// Navigation:
//   Supplier?, Buyer?, 
//   ICollection<ShipmentItem>, 
//   ICollection<ShipmentDocument>,
//   ICollection<ShipmentStatusLog>
//
// Computed:
//   string CurrentStatus => ShipmentType == Import 
//       ? ImportStatus.ToString() : ExportStatus.ToString()
//   bool CanDelete => (ImportStatus == ImportStatus.Draft || ExportStatus == ExportStatus.Draft)
```

### 3.3 ShipmentItem.cs
```csharp
// Properties:
//   Id, ShipmentId, PartId, PartNumber (string), PartName (string)
//   Quantity (int), UnitWeight (decimal), UnitPrice (decimal), Currency
//   TotalWeight (decimal, computed: Quantity * UnitWeight)
//   TotalPrice (decimal, computed: Quantity * UnitPrice)
//
// Navigation: Shipment, Part?
```

### 3.4 ShipmentDocument.cs
```csharp
// Properties:
//   Id, ShipmentId, DocumentType (enum), FileName, FilePath
//   FileSize (long), UploadedAt, UploadedBy
//   Notes
//
// Navigation: Shipment
```

### 3.5 ShipmentStatusLog.cs
```csharp
// Properties:
//   Id, ShipmentId, StatusFrom (string), StatusTo (string)
//   ChangedAt, ChangedBy, Notes
//
// Navigation: Shipment
```

### 3.6 Part.cs
```csharp
// Properties:
//   Id, PartNumber (unique), PartName, Category
//   Description, UnitWeight (decimal), StandardPrice (decimal)
//   IsActive (bool)
```

### 3.7 Enums
```csharp
// ShipmentType   : Import = 1, Export = 2

// ImportStatus   : Draft=1, Confirmed=2, InTransit=3, ArrivedAtPort=4,
//                  CustomsClearance=5, WarehouseReceived=6, Completed=7

// ExportStatus   : Draft=1, Confirmed=2, Dispatched=3, InTransit=4,
//                  Delivered=5, ConfirmedByReceiver=6, Completed=7

// DocumentType   : Invoice=1, PackingList=2, BillOfLading=3,
//                  DeliveryNote=4, CustomsDeclaration=5, Other=6
```

---

## SECTION 4 — DATABASE (SQL Server)

### 4.1 Connection String (appsettings.json)
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=LogiTrackDb;Trusted_Connection=True;"
  },
  "FileStorage": {
    "UploadPath": "wwwroot/uploads"
  }
}
```

### 4.2 Stored Procedures — wajib dibuat

**SP 1: sp_UpdateShipmentStatus** [MVP]
```sql
-- Parameter: @ShipmentId INT, @NewStatus NVARCHAR(50), @ChangedBy NVARCHAR(100), @Notes NVARCHAR(500)
-- Logic:
--   1. Ambil status saat ini dari Shipment
--   2. Validasi: status baru harus satu langkah lebih maju (value enum + 1)
--   3. UPDATE Shipments SET ImportStatus/ExportStatus = @NewStatus, UpdatedAt = GETUTCDATE()
--   4. INSERT INTO ShipmentStatusLogs (ShipmentId, StatusFrom, StatusTo, ChangedAt, ChangedBy, Notes)
--   5. Jika validasi gagal: RAISERROR dengan pesan jelas
--   6. Return: 1 jika sukses, 0 jika gagal
```

**SP 2: sp_GetShipmentSummary** [MVP]
```sql
-- Parameter: @ShipmentId INT
-- Return: semua detail shipment beserta jumlah item, jumlah dokumen, dan log status
-- Gunakan JOIN ke ShipmentItems, ShipmentDocuments, ShipmentStatusLogs
```

**SP 3: sp_GetDashboardStats** [MVP]
```sql
-- Return (single row):
--   TotalImportActive    (status bukan Completed dan bukan Draft)
--   TotalExportActive    (status bukan Completed dan bukan Draft)
--   TotalImportToday     (CreatedAt = today)
--   TotalExportToday     (CreatedAt = today)
--   TotalOverdue         (ETA < GETDATE() dan status belum Completed)
--   RecentShipments      (query terpisah: 10 shipment terbaru)
```

**SP 4: sp_GetShipmentReport** [POST-MVP]
```sql
-- Parameter: @StartDate DATE, @EndDate DATE, @ShipmentType NVARCHAR(10)
-- Return: laporan shipment untuk periode tertentu
```

### 4.3 Indexes
```sql
CREATE UNIQUE INDEX IX_Shipments_ShipmentNumber ON Shipments(ShipmentNumber);
CREATE INDEX IX_Shipments_Type_Status ON Shipments(ShipmentType, ImportStatus, ExportStatus);
CREATE INDEX IX_Shipments_ETA ON Shipments(ETA) WHERE IsDeleted = 0;
CREATE INDEX IX_ShipmentItems_ShipmentId ON ShipmentItems(ShipmentId);
CREATE INDEX IX_ShipmentDocuments_ShipmentId_Type ON ShipmentDocuments(ShipmentId, DocumentType);
CREATE INDEX IX_StatusLogs_ShipmentId_ChangedAt ON ShipmentStatusLogs(ShipmentId, ChangedAt DESC);
CREATE UNIQUE INDEX IX_Parts_PartNumber ON Parts(PartNumber) WHERE IsActive = 1;
```

---

## SECTION 5 — APPLICATION LAYER

### 5.1 ServiceResult<T> — wajib ada di Domain/Common
```csharp
public class ServiceResult<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    public List<string> Errors { get; set; } = new();

    public static ServiceResult<T> Ok(T data, string message = "Success")
        => new() { Success = true, Data = data, Message = message };

    public static ServiceResult<T> Fail(string message, List<string>? errors = null)
        => new() { Success = false, Message = message, Errors = errors ?? new() };
}
```

### 5.2 IShipmentRepository — method wajib
```csharp
Task<Shipment?> GetByIdAsync(int id);
Task<Shipment?> GetByIdWithDetailsAsync(int id);   // include Items, Documents, Logs
Task<Shipment?> GetByShipmentNumberAsync(string number);
Task<IEnumerable<Shipment>> GetAllAsync(ShipmentType? type = null);
Task<IEnumerable<Shipment>> GetActiveAsync();
Task<IEnumerable<Shipment>> GetOverdueAsync();
Task AddAsync(Shipment shipment);
Task UpdateAsync(Shipment shipment);
Task<bool> UpdateStatusAsync(int shipmentId, string newStatus, string changedBy, string notes); // panggil SP
Task<DashboardStatsDto> GetDashboardStatsAsync(); // panggil SP
```

### 5.3 ShipmentService — method wajib

**[MVP]**
```csharp
// CreateImportShipmentAsync(CreateShipmentDto dto)
//   → generate ShipmentNumber format IMP-YYYYMM-XXXX
//   → set default status = ImportStatus.Draft
//   → simpan ke DB
//   → return ServiceResult<Shipment>

// CreateExportShipmentAsync(CreateShipmentDto dto)
//   → generate ShipmentNumber format EXP-YYYYMM-XXXX
//   → set default status = ExportStatus.Draft
//   → return ServiceResult<Shipment>

// UpdateStatusAsync(int shipmentId, string newStatus, string changedBy, string notes)
//   → validasi dokumen wajib (BR-08):
//       jika Import mau ke InTransit → cek Invoice + PackingList sudah ada
//       jika Export mau ke Dispatched → cek DeliveryNote sudah ada
//   → panggil repo.UpdateStatusAsync (yang memanggil SP)
//   → jika sukses: trigger SignalR broadcast
//   → return ServiceResult<bool>

// GetShipmentDetailAsync(int id)
//   → panggil repo.GetByIdWithDetailsAsync
//   → map ke ShipmentDetailDto
//   → return ServiceResult<ShipmentDetailDto>
```

**[POST-MVP]**
```csharp
// GetReportAsync(DateTime start, DateTime end, ShipmentType? type)
// GetOverdueShipmentsAsync()
// RecalculateTotalsAsync(int shipmentId)   // update TotalWeight & TotalValue dari items
```

### 5.4 DocumentService — method wajib [MVP]
```csharp
// UploadDocumentAsync(int shipmentId, IFormFile file, DocumentType type, string uploadedBy)
//   → validasi: file tidak boleh lebih dari 10MB
//   → validasi: extension hanya .pdf, .jpg, .png, .xlsx
//   → simpan file ke wwwroot/uploads/{shipmentId}/
//   → simpan record ke ShipmentDocuments
//   → return ServiceResult<ShipmentDocument>

// GetDocumentsByShipmentAsync(int shipmentId)
//   → return list dokumen

// DeleteDocumentAsync(int documentId, string deletedBy)
//   → hapus file fisik dari storage
//   → hapus record dari DB
```

---

## SECTION 6 — SIGNALR [MVP]

### 6.1 ShipmentHub.cs
```csharp
// Namespace : LogiTrack.Web.Hubs
// Route     : /hubs/shipment

// Methods:
// JoinShipmentGroup(string shipmentNumber)
//   → AddToGroupAsync(Context.ConnectionId, $"shipment-{shipmentNumber}")

// JoinDashboardGroup()
//   → AddToGroupAsync(Context.ConnectionId, "dashboard")

// Cara trigger dari ShipmentService (inject IHubContext<ShipmentHub>):
//
// Saat status berubah:
// await _hub.Clients.Group($"shipment-{shipmentNumber}").SendAsync("StatusUpdated", new {
//     shipmentNumber,
//     newStatus,
//     changedAt = DateTime.Now,
//     changedBy
// });
//
// await _hub.Clients.Group("dashboard").SendAsync("DashboardRefresh", new {
//     message = $"Shipment {shipmentNumber} updated to {newStatus}"
// });
```

### 6.2 signalr-client.js
```javascript
// Buat koneksi ke /hubs/shipment
//
// Di halaman Detail Shipment:
//   → JoinShipmentGroup(shipmentNumber)
//   → Listen "StatusUpdated":
//       update badge status di halaman
//       tambah row baru di tabel status log tanpa refresh
//       tampilkan toast notification
//
// Di halaman Dashboard:
//   → JoinDashboardGroup()
//   → Listen "DashboardRefresh":
//       tampilkan toast dengan pesan update
//       update counter di summary cards
```

---

## SECTION 7 — WEB CONTROLLERS [MVP]

### 7.1 ShipmentController.cs
```csharp
// GET  Index()                    → list shipment, support filter: type, status, search
// GET  Create(ShipmentType type)  → form buat shipment baru
// POST Create(CreateShipmentDto)  → panggil service, redirect ke Detail
// GET  Detail(int id)             → detail lengkap + timeline status + dokumen + items
// GET  UpdateStatus(int id)       → form update status (tampilkan status berikutnya)
// POST UpdateStatus(UpdateStatusDto) → panggil service.UpdateStatusAsync, redirect ke Detail
// POST Delete(int id)             → soft delete, hanya jika status masih Draft
```

### 7.2 DocumentController.cs
```csharp
// GET  Upload(int shipmentId)          → form upload dokumen
// POST Upload(UploadDocumentDto)       → panggil documentService.UploadDocumentAsync
// GET  Download(int documentId)        → stream file ke browser
// POST Delete(int documentId)          → hapus dokumen
```

### 7.3 HomeController.cs (Dashboard)
```csharp
// GET Index()
//   → panggil DashboardService.GetStatsAsync() yang return:
//       TotalImportActive, TotalExportActive
//       TotalImportToday, TotalExportToday
//       TotalOverdue (ETA sudah lewat tapi belum Completed)
//       RecentShipments (10 terbaru, mix import + export)
```

---

## SECTION 8 — VIEWS [MVP]

### 8.1 _Layout.cshtml
- Navbar: Dashboard, Import Shipment, Export Shipment, Master Data
- Include Bootstrap 5 CDN
- Include DataTables CSS/JS CDN
- Include SignalR: `https://cdnjs.cloudflare.com/ajax/libs/microsoft-signalr/7.0.0/signalr.min.js`
- Toast container pojok kanan bawah
- Badge notifikasi di navbar untuk shipment overdue

### 8.2 Home/Index.cshtml (Dashboard) [MVP]
- 5 summary cards: Import Aktif, Export Aktif, Import Hari Ini, Export Hari Ini, Overdue
- Card overdue diberi warna merah jika > 0
- Tabel 10 shipment terbaru (DataTables, no server-side)
- SignalR: join dashboard group, update counter saat ada broadcast

### 8.3 Shipment/Detail.cshtml [MVP]
Halaman ini adalah inti dari aplikasi. Harus memuat:

**Panel kiri — Info Shipment:**
- Nomor shipment, tipe (badge), status saat ini (badge berwarna)
- Supplier/Buyer, Origin → Destination
- ETD, ETA, Actual Arrival
- Total Weight, Total Value

**Panel kanan — Timeline Status:**
- Gunakan partial view `_StatusTimeline.cshtml`
- Tampilkan semua tahap status sebagai timeline vertikal
- Tahap yang sudah dilewati: hijau dengan centang
- Tahap saat ini: biru dengan animasi pulse
- Tahap berikutnya: abu-abu
- Tombol "Update to [Next Status]" di bawah timeline
- SignalR: timeline terupdate real-time tanpa refresh

**Bawah — Tab Section:**
- Tab 1: Daftar Item Part (tabel: PartNumber, PartName, Qty, Weight, Price)
- Tab 2: Dokumen (list dengan icon tipe, tanggal upload, tombol download + delete)
- Tab 3: Status History (tabel: status dari → ke, waktu, oleh, catatan)

### 8.4 Shipment/Create.cshtml [MVP]
- Pilihan tipe: Import / Export (radio button, mengubah form yang muncul)
- Import: pilih Supplier (dropdown), isi Origin Country, Currency, ETD, ETA, Notes
- Export: pilih Buyer (dropdown), isi Destination, Currency, ETD, ETA, Notes
- Setelah submit, redirect ke Detail untuk tambah items

---

## SECTION 9 — REST API [POST-MVP kecuali Tracking]

### 9.1 TrackingApiController.cs [MVP]
```csharp
// GET /api/tracking/{shipmentNumber}
// Public endpoint (no auth required)
// Return: info publik shipment — nomor, status, ETA, timeline status
// Ini berguna untuk demo: "sistem ini bisa diintegrasikan ke portal eksternal"
```

### 9.2 ShipmentsApiController.cs [POST-MVP]
```
GET    /api/shipments              → list semua (dengan filter)
GET    /api/shipments/{id}         → detail
POST   /api/shipments/import       → buat import shipment
POST   /api/shipments/export       → buat export shipment
PUT    /api/shipments/{id}/status  → update status
GET    /api/shipments/overdue      → list yang overdue
```

### 9.3 DocumentsApiController.cs [POST-MVP]
```
GET    /api/documents/{shipmentId}       → list dokumen
POST   /api/documents/{shipmentId}       → upload (multipart/form-data)
DELETE /api/documents/{documentId}       → hapus
```

### 9.4 Response Format Standar
```json
{
  "success": true,
  "message": "Status updated successfully",
  "data": {
    "shipmentNumber": "IMP-202603-0001",
    "previousStatus": "Confirmed",
    "newStatus": "InTransit",
    "updatedAt": "2026-03-05T10:30:00Z"
  }
}
```

---

## SECTION 10 — PROGRAM.CS

```csharp
// Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Repositories
builder.Services.AddScoped<IShipmentRepository, ShipmentRepository>();
builder.Services.AddScoped<IShipmentItemRepository, ShipmentItemRepository>();
builder.Services.AddScoped<IShipmentDocumentRepository, ShipmentDocumentRepository>();
builder.Services.AddScoped<IPartRepository, PartRepository>();
builder.Services.AddScoped<ISupplierRepository, SupplierRepository>();
builder.Services.AddScoped<IBuyerRepository, BuyerRepository>();

// Services
builder.Services.AddScoped<ShipmentService>();
builder.Services.AddScoped<DocumentService>();
builder.Services.AddScoped<PartService>();
builder.Services.AddScoped<DashboardService>();

// SignalR
builder.Services.AddSignalR();
app.MapHub<ShipmentHub>("/hubs/shipment");

// Serilog
builder.Host.UseSerilog((ctx, lc) => lc
    .WriteTo.Console()
    .WriteTo.File("logs/logitrack-.log", rollingInterval: RollingInterval.Day));

// Swagger (API project)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
```

---

## SECTION 11 — SEED DATA

```
Suppliers (untuk Import):
  1. Denso Corporation     | JP | denso@supplier.com
  2. Aisin Seiki Co.       | JP | aisin@supplier.com
  3. Sumitomo Electric     | JP | sumitomo@supplier.com

Buyers (untuk Export):
  1. Toyota Motor Manufacturing Indonesia (TMMIN) | Karawang
  2. Toyota Astra Motor (TAM)                     | Jakarta

Parts:
  1. PN-001 | Brake Pad Set         | Brakes    | 2.5kg  | $45.00
  2. PN-002 | Engine Oil Filter     | Engine    | 0.3kg  | $12.00
  3. PN-003 | Air Filter            | Engine    | 0.5kg  | $18.00
  4. PN-004 | Spark Plug Set        | Ignition  | 0.2kg  | $35.00
  5. PN-005 | Timing Belt           | Engine    | 0.8kg  | $65.00

Shipments (sample):
  IMP-202603-0001 | Import | Denso | JP→ID | Status: WarehouseReceived | ETA: 2026-03-01
  IMP-202603-0002 | Import | Aisin | JP→ID | Status: InTransit         | ETA: 2026-03-10
  IMP-202603-0003 | Import | Sumitomo | JP→ID | Status: Draft          | ETA: 2026-03-20
  EXP-202603-0001 | Export | → TMMIN Karawang | Status: Delivered      | ETA: 2026-03-04
  EXP-202603-0002 | Export | → TAM Jakarta    | Status: Dispatched     | ETA: 2026-03-06

Dokumen (untuk IMP-202603-0001):
  - Invoice_IMP-202603-0001.pdf  | DocumentType: Invoice
  - PackingList_IMP-202603-0001.pdf | DocumentType: PackingList
  - BL_IMP-202603-0001.pdf      | DocumentType: BillOfLading

Status Logs (untuk semua shipment sesuai statusnya saat ini)
```

---

## SECTION 12 — README.md

```markdown
# LogiTrack — Import/Export Parts Management System

Sistem manajemen logistik untuk import dan export part otomotif.
Dibangun dengan ASP.NET Core MVC, C#, SQL Server, dan SignalR.

## Tech Stack
- Backend  : ASP.NET Core 8 MVC + Web API
- Database : SQL Server (LocalDB)
- Real-time: SignalR
- UI       : Bootstrap 5 + DataTables.js
- Pattern  : Clean Architecture, Repository Pattern, DI

## Prerequisites
- .NET 8 SDK
- SQL Server LocalDB (termasuk di Visual Studio 2022)
- Visual Studio 2022 atau VS Code

## Setup
1. Clone repository
2. dotnet restore
3. dotnet ef database update --project LogiTrack.Infrastructure --startup-project LogiTrack.Web
4. dotnet run --project LogiTrack.Web
5. Buka: https://localhost:5001

## API Docs
https://localhost:5002/swagger

## Fitur Utama
- Manajemen shipment import (dari supplier luar negeri)
- Manajemen shipment export (ke pabrik perakitan)
- Tracking status real-time dengan SignalR
- Upload & manajemen dokumen (Invoice, Packing List, dll)
- Dashboard statistik & monitoring overdue
- REST API dengan dokumentasi Swagger
```

---

## SECTION 13 — ACCEPTANCE CRITERIA

### MVP — Harus selesai dalam 3-5 hari pertama:
- [ ] `dotnet build` berjalan tanpa error di semua project
- [ ] `dotnet ef database update` berhasil membuat semua tabel, SP, dan index
- [ ] Seed data tersedia setelah migration
- [ ] Dashboard tampil dengan summary stats (panggil sp_GetDashboardStats)
- [ ] Bisa membuat Import Shipment baru
- [ ] Bisa membuat Export Shipment baru
- [ ] Halaman Detail Shipment tampil lengkap (info + timeline + tab)
- [ ] Update status berfungsi dan memanggil sp_UpdateShipmentStatus
- [ ] BR-04 terpenuhi: status tidak bisa mundur
- [ ] BR-08 terpenuhi: dokumen wajib dicek sebelum status maju
- [ ] Upload dokumen berfungsi (PDF/image tersimpan di wwwroot/uploads)
- [ ] Download dokumen berfungsi
- [ ] SignalR: status timeline terupdate real-time saat status berubah
- [ ] SignalR: toast notification muncul di halaman yang sedang dibuka
- [ ] GET /api/tracking/{shipmentNumber} berfungsi tanpa auth
- [ ] README.md lengkap

### POST-MVP — Dikerjakan setelah interview jika diterima:
- [ ] Full REST API dengan JWT auth
- [ ] Laporan shipment per periode (export Excel/PDF)
- [ ] Filter & search lanjutan di halaman list
- [ ] Notifikasi overdue otomatis (background service)
- [ ] Master data management (CRUD Supplier, Buyer, Part)

---

*Dokumen ini adalah single source of truth untuk LogiTrack.*
*MVP diselesaikan dalam 3-5 hari. POST-MVP dilanjutkan setelah itu.*
