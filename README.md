# Barangay e-Serbisyo
### Barangay / Community Facility & Document Request Portal

A web system for a barangay hall's document requests. Staff register residents, keep the list of
documents the barangay issues (clearances, certificates, IDs), file requests for residents, take
simulated payments (cash, GCash, Maya; no real money), and move each request from submission to release.

Built with **ASP.NET Core MVC (C#)**, **Entity Framework Core** with **MySQL**, and **Bootstrap 5**.

## Members and roles

| Member | Role | Main work in this repo |
|---|---|---|
| Bulan, Zaldy Marcus B. ([@retniw000](https://github.com/retniw000)) | Project lead | Project setup (`Program.cs`, `appsettings.json`), layout and theme, dashboard (`HomeController`), README, pull requests |
| Del Mundo, Matthew (@username) | Database and models | `Models/` (Resident, DocumentType, ClearanceRequest, PaymentRecord), `Data/BarangayContext.cs`, EF Core migrations |
| Librado, Calvin Terrence ([@terrence0716](https://github.com/terrence0716)) | Residents module | `ResidentsController` and `Views/Residents` |
| Orongan, Leandro Ulysis (@username) | Document types and payments modules | `DocumentTypesController`, `PaymentRecordsController` and their views |
| Paz, Laurence (@username) | Requests module | `ClearanceRequestsController` and `Views/ClearanceRequests` (request workflow) |

## Objectives

- Keep residents, document types, requests and payments in one relational MySQL database.
- Give barangay staff full Create, Read, Search/Filter, Update and Delete for each record.
- Enforce the office's rules automatically: one open request per document, payment before
  processing, OR numbers on approved payments, and no deleting records that others depend on.

## System architecture

```
 Browser ──HTTP──▶ ASP.NET Core MVC (C#)                                   MySQL / MariaDB
                   ┌───────────────────────────────────────────────┐       (XAMPP)
                   │ Controllers   Residents, DocumentTypes,       │
                   │               ClearanceRequests, PaymentRecords│       barangay_portal
                   │      │  LINQ                                  │        Residents
                   │      ▼                                        │  SQL   DocumentTypes
                   │ BarangayContext (EF Core DbContext) ──────────┼──────▶ ClearanceRequests
                   │      ▲                                        │        PaymentRecords
                   │ Models   data annotations = validation rules  │
                   │      │                                        │
 Browser ◀──HTML── │ Razor Views (Bootstrap 5 cards, tables, badges)│
                   └───────────────────────────────────────────────┘
```

**Tech stack:** C# · ASP.NET Core MVC (.NET 10) · Entity Framework Core 9 · Pomelo MySQL provider ·
MySQL 8 or MariaDB (XAMPP) · Razor views · Bootstrap 5 + Bootstrap Icons · jQuery Validation (client side)

- **Models** carry the validation rules as data annotations (`[Required]`, `[StringLength]`, `[Range]`,
  `[RegularExpression]`), checked in the browser and again on the server.
- **Controllers** query with LINQ through `BarangayContext` and apply the business rules before saving.
- **Real-time tables:** every list page asks `/Home/Stamp` every 4 seconds whether any table changed;
  if another user added, edited or deleted something, the table reloads and new rows are highlighted.

## Database

```
Resident 1 ──── * ClearanceRequest * ──── 1 DocumentType
                        │ 1
                        * PaymentRecord
```

| Table | Columns |
|---|---|
| **Residents** | Id (PK), FirstName, MiddleName, LastName, BirthDate, Sex, CivilStatus, Address, Purok, ContactNumber, ResidentSinceYear, IsVoter, CreatedAt, UpdatedAt |
| **DocumentTypes** | Id (PK), Name (unique), Description, Fee, ProcessingDays, ValidityMonths, Requirements, IsActive, UpdatedAt |
| **ClearanceRequests** | Id (PK), ReferenceNo (unique), ResidentId (FK), DocumentTypeId (FK), Purpose, Copies, Status, Remarks, CreatedAt, UpdatedAt, ReleasedAt |
| **PaymentRecords** | Id (PK), ClearanceRequestId (FK), Amount, Method, ReferenceNo, OrNumber (unique), Status, PaidAt, VerifiedBy |

- Resident → Requests and DocumentType → Requests: **Restrict** (can't delete while requests exist).
- Request → Payments: **Cascade** (payments are deleted with their request).
- The six document types the barangay issues are seeded by the first migration. Residents and requests start empty.

## CRUD modules and rules

| Module | Create | Read / Search / Filter | Update | Delete |
|---|---|---|---|---|
| Residents | Add resident | Search name or street, filter by purok; details with request history | Edit | Blocked if the resident has requests |
| Document types | Add document type | Search name, filter open/off | Edit fee, days, validity, requirements, open/off | Blocked if any request uses it |
| Requests | New request | Search request no. or resident, filter by status and document; status count cards | Edit purpose/copies before approval; workflow steps | Only new, rejected or cancelled requests with nothing paid |
| Payments | Simulate a cash, GCash or Maya payment (approved or declined) | Search request/OR/reference no. or name, filter by status and method | Approved payment issues an OR and moves the request to Processing | Only declined payments |

**Request workflow:** Submitted → Under review → For payment → Processing → Ready for pickup → Released
(or Rejected with a reason, or Cancelled).

- A resident can't have two open requests for the same document.
- Amount due is always fee × copies, computed by the system.
- Free documents (₱0) skip payment: approving them records a waived payment and moves to Processing.
- Payments are **simulated**: no real money is charged and nothing connects to GCash or Maya.
  Staff choose a method and a result. Approved gets an OR number at once; declined lets the resident pay again.
  GCash/Maya payments get a made-up 12-digit reference number.
- Reference numbers are `YEAR-0001`, `YEAR-0002`, …; OR numbers start at 4401.

## Setup and installation

**You need:** [XAMPP](https://www.apachefriends.org/) (MySQL), the [.NET 10 SDK](https://dotnet.microsoft.com/download), and Git.

1. **Clone**
   ```bash
   git clone https://github.com/retniw000/Barangay-Community-Facility-Document-Request-Portal.git
   cd Barangay-Community-Facility-Document-Request-Portal/BarangayPortalMvc
   ```
2. **Start MySQL** in the XAMPP Control Panel.
3. **Check the connection string** in `appsettings.json`. The default works with XAMPP (user `root`, no password):
   ```json
   "BarangayDb": "Server=localhost;Port=3306;Database=barangay_portal;User=root;Password=;"
   ```
4. **Create the database and tables** with the EF Core migrations:
   ```bash
   dotnet tool install --global dotnet-ef
   dotnet ef database update
   ```
5. **Run**
   ```bash
   dotnet run
   ```
   Open the address it prints (e.g. `http://localhost:5209`).

If a page says MySQL isn't running, start it in XAMPP and reload.

## Project structure

```
BarangayPortalMvc/
  Program.cs                     services, EF Core + MySQL, routing
  appsettings.json               connection string, barangay and staff name
  Models/                        Resident, DocumentType, ClearanceRequest, PaymentRecord (+ enums)
  Data/BarangayContext.cs        DbContext: tables, relationships, unique indexes, seed data
  Migrations/                    EF Core migrations (create the MySQL tables)
  Controllers/                   Home, Residents, DocumentTypes, ClearanceRequests, PaymentRecords
  Views/                         Razor views per controller + Shared (layout, alerts, status badges)
  wwwroot/                       site.css (theme), site.js (live refresh), Bootstrap and jQuery
.github/workflows/build.yml      builds the app on every pull request into main
```

## Branches

Each member worked on a `feature/...` branch, merged into `dev` through a pull request.
`dev` was merged into `main` through a final pull request.
