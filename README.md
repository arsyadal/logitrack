# LogiTrack — Import/Export Parts Management System

Sistem manajemen logistik untuk import dan export part otomotif.
Dibangun dengan ASP.NET Core MVC, C#, SQL Server, dan SignalR.

## Tech Stack
- Backend  : ASP.NET Core 10 MVC + Web API
- Database : SQL Server (Docker container)
- Real-time: SignalR
- UI       : Bootstrap 5 + DataTables.js + Bootstrap Icons
- Pattern  : Clean Architecture, Repository Pattern, DI, Stored Procedures

## Prerequisites
- .NET 10 SDK
- Docker Desktop (untuk SQL Server)
- SQL Server Docker image: `mcr.microsoft.com/mssql/server:2022-latest`

## Setup

### 1. Start SQL Server
```bash
docker run -d --name logitrack-sqlserver \
  -e "ACCEPT_EULA=Y" \
  -e "MSSQL_SA_PASSWORD=LogiTrack2026" \
  -p 1435:1433 \
  mcr.microsoft.com/mssql/server:2022-latest
```

### 2. Restore & Apply Migrations
```bash
dotnet restore
dotnet ef database update --project LogiTrack.Infrastructure --startup-project LogiTrack.Web
```

### 3. Run Web Application
```bash
dotnet run --project LogiTrack.Web
# Open: http://localhost:5280
```

### 4. Run API (optional, separate terminal)
```bash
dotnet run --project LogiTrack.API
# Swagger: http://localhost:5xxx/swagger
```

## Connection String (appsettings.json)
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1435;Database=LogiTrackDb;User Id=sa;Password=LogiTrack2026;TrustServerCertificate=True;Encrypt=False;"
  }
}
```

## Seed Data
Setelah aplikasi pertama kali dijalankan, seed data berikut akan otomatis dibuat:
- 3 Suppliers: Denso, Aisin, Sumitomo
- 2 Buyers: TMMIN Karawang, TAM Jakarta
- 5 Parts: PN-001 s/d PN-005
- 5 Shipments: 3 Import + 2 Export dengan berbagai status

## Fitur MVP
- Dashboard: summary stats (import aktif, export aktif, overdue)
- Shipment Import: buat, lihat detail, update status step-by-step
- Shipment Export: buat, lihat detail, update status step-by-step
- Status Timeline: visual timeline dengan riwayat perubahan
- Upload Dokumen: PDF/JPG/PNG/XLSX max 10MB
- Download Dokumen: stream langsung dari server
- SignalR: status update real-time di halaman detail dan dashboard
- REST API: GET /api/tracking/{shipmentNumber} (public, no auth)

## Business Rules yang Diimplementasikan
- BR-01: Nomor shipment auto-generate (IMP-YYYYMM-XXXX / EXP-YYYYMM-XXXX)
- BR-02/03: Status wajib maju secara berurutan (enforced via Stored Procedure)
- BR-04: Status tidak bisa mundur
- BR-05: Setiap perubahan status dicatat di ShipmentStatusLogs
- BR-06: Shipment tidak bisa dihapus jika sudah melewati Draft
- BR-07: SignalR broadcast saat status berubah
- BR-08: Dokumen wajib sebelum status maju (Invoice+PackingList untuk InTransit, DeliveryNote untuk Dispatched)
- BR-09: Total weight dan value dihitung dari items

## Stored Procedures
- `sp_UpdateShipmentStatus` — validasi dan update status dengan log
- `sp_GetShipmentSummary` — summary lengkap satu shipment
- `sp_GetDashboardStats` — statistik dashboard

## API Endpoints
- `GET /api/tracking/{shipmentNumber}` — public tracking endpoint

## Project Structure
```
LogiTrack/
├── LogiTrack.Domain/          # Entities, Enums, Common
├── LogiTrack.Application/     # Interfaces, Services, DTOs
├── LogiTrack.Infrastructure/  # DbContext, Repositories, Migrations
├── LogiTrack.Web/             # MVC Controllers, Views, SignalR Hub
└── LogiTrack.API/             # REST API Controllers
```
# logitrack
