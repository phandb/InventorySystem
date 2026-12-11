# Lab Inventory System

A web-based laboratory inventory management system built with **ASP.NET Core MVC** and **SQL Server**. It replaces a Microsoft Access desktop application with a multi-user web app that has its own secure login, role-based permissions, and a full record history.

> This repository uses **fake sample data** only. No real laboratory data is included.

## Features

- **Items**: list with search, category and status filters, sortable columns, and badges for low stock, expired, and expiring-soon items; details, add, and edit pages
- **Next item number** filled in automatically when adding an item (highest number + 1, never reused)
- **No deletes (CRU, not CRUD)**: records are deactivated and reactivated, never deleted, to keep a complete history. Enforced in the app and by the database
- **Many-to-many** link between items and the lab methods that use them
- **Login system** with ASP.NET Core Identity: hashed passwords, account lockout after 5 failed attempts, no public sign-up
- **Role-based access** (Analyst, Admin, Super Admin) using named authorization policies
- **Role-aware navigation**: the sidebar only shows the pages each role can use
- **15-minute idle timeout** with an on-screen warning and automatic logout
- Responsive layout with a top bar, collapsible sidebar, and main content area

## Tech stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core MVC, .NET 11 |
| Data access | Entity Framework Core 11 (code-first, migrations) |
| Database | SQL Server Express |
| Authentication | ASP.NET Core Identity |
| Front end | Razor views, Bootstrap 5.3, Bootstrap Icons |
| Tools | Visual Studio 2026, LibMan, Git |

## Roles and permissions

| Permission | Analyst | Admin | Super Admin |
|---|:-:|:-:|:-:|
| View, search, add, edit, deactivate items | ✓ | ✓ | ✓ |
| Manage categories and methods | | ✓ | ✓ |
| Inventory reports | | ✓ | ✓ |
| View the audit log | | ✓ | ✓ |
| Manage Analyst accounts | | ✓ | ✓ |
| Manage Admin and Super Admin accounts | | | ✓ |
| System settings | | | ✓ |

Permissions are defined once as policies in `Program.cs` and used by both the controllers and the sidebar.

## Getting started

### Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download) (included with Visual Studio 2026)
- SQL Server Express (instance `.\SQLEXPRESS`)

### 1. Clone the repository

```bash
git clone https://github.com/<your-username>/InventorySystem.git
cd InventorySystem
```

### 2. Check the connection string

`appsettings.json` connects to `.\SQLEXPRESS` with Windows authentication and creates a database named `LabInventory`. Change it if your SQL Server instance is different.

### 3. Set up User Secrets

The first Super Admin account and the test users get their passwords from User Secrets, so no password is ever stored in the repository. In Visual Studio, right-click the project and choose **Manage User Secrets**, then add:

```json
{
  "SeedAdmin": {
    "Email": "you@example.com",
    "Password": "Choose-A-Strong-Passw0rd!"
  },
  "DevUsers": {
    "Password": "Test-User-Passw0rd!"
  }
}
```

Passwords need at least 8 characters, with an uppercase letter, a lowercase letter, a digit, and a symbol.

### 4. Create the database

In the Package Manager Console:

```powershell
Update-Database
```

### 5. Run

Press **F5**. On first run in Development, the app creates:

- the three roles and your Super Admin account
- two test accounts, `analyst@lab.test` and `admin@lab.test`, using the `DevUsers` password
- sample categories, methods, and 17 items

## Project structure

```
InventorySystem
├── Authorization/   Policy names
├── Controllers/     Account, Home, Items
├── Data/            ApplicationDbContext, seeders
├── Migrations/      EF Core migrations
├── Models/          Entities (Item, Category, Method, ItemMethod, ApplicationUser) and roles
├── ViewModels/      Form and list view models
├── Views/           Razor views and shared layout
└── wwwroot/         CSS, JavaScript (idle timer), libraries
```

## Roadmap

- [ ] Categories and methods management
- [ ] Biannual inventory reports by category or method
- [ ] Audit log of every change
- [ ] User management
- [ ] Dashboard with low-stock and expiring-soon summaries
- [ ] Import of real data from the Access database
