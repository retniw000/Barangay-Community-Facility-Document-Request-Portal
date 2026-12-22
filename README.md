# Barangay e-Serbisyo
**Barangay Community Facility & Document Request Portal**: PUP CCIS · BSCS 3-5 · Application Development

A web system for barangay staff to register residents, manage document types and fees, file and track document requests, and record simulated payments (no real money is charged).

**Tech stack:** ASP.NET Core MVC (C#, .NET 10) · Entity Framework Core · SQLite · Razor views · Bootstrap 5

## Members and roles

| Member | GitHub | Role |
|---|---|---|
| Bulan, Zaldy Marcus B. | [@retniw000](https://github.com/retniw000) | Project lead: setup, layout, dashboard, merging |
| Del Mundo, Matthew A. | [@Pwyllt](https://github.com/Pwyllt) | Database and models |
| Librado, Calvin Terrence D. | [@terrence0716](https://github.com/terrence0716) | Residents module |
| Orongan, Leandro Ulysis T. | [@junoblabla](https://github.com/junoblabla) | Document types and payments modules |
| Paz, Laurence H. | [@LaurencePaz](https://github.com/LaurencePaz) | Requests module |

## Architecture

MVC: controllers handle each page, EF Core stores the data in SQLite, and Razor views display it.

```
BarangayPortalMvc/
├── Controllers/   Residents, DocumentTypes, ClearanceRequests, PaymentRecords, Home
├── Models/        Resident, DocumentType, ClearanceRequest, PaymentRecord
├── Data/          BarangayContext (EF Core)
├── Views/         Razor pages for each module
└── wwwroot/       CSS, JS, images
```

## Setup

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download).
2. Run:
   ```
   cd BarangayPortalMvc
   dotnet run
   ```
3. Open the address shown in the terminal. The database file `barangay.db` and its tables are created automatically on first run.
