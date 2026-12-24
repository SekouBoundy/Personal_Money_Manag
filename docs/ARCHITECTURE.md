# Personal Money Manager — System Architecture (WinForms)

## 1. Overview
**Personal Money Manager** is a fully local, offline-first C# **Windows Forms** desktop application built with **.NET 10 (`net10.0-windows`)**, **Entity Framework Core**, and **SQLite**. Every screen has a Visual Studio Designer-compatible `*.cs` + `*.Designer.cs` pair.

## 2. Technology Stack
| Layer | Technology | Purpose |
| :--- | :--- | :--- |
| **UI Framework** | Windows Forms (WinForms) | Classic desktop UI with full Visual Studio Designer (`*.Designer.cs`) |
| **Charts** | Custom GDI+ (`Paint` events) | Zero-dependency Bar & Donut charts with Dark/Light support |
| **ORM / Data Access** | Entity Framework Core + SQLite | Local single-file relational database (`personal_money_manager.db`) |
| **Import / Export** | `ClosedXML` + CSV parser | Import & export transactions in `.xlsx` and `.csv` formats |
| **Security** | PBKDF2-SHA256 | Optional local PIN/password lock (`LockForm`) with 16-byte random salt |
| **IDE** | Visual Studio Community | Native drag-and-drop Form Designer & debugger |

## 3. High-Level Architecture Diagram

```mermaid
flowchart TB
    subgraph UI["Presentation Layer (WinForms Forms & UserControls)"]
        Main["MainForm (+ MainForm.Designer.cs)"]
        Lock["LockForm (+ LockForm.Designer.cs)"]
        Dash["DashboardControl (KPIs & GDI+ Charts)"]
        Pages["Feature Controls (Accounts, Transactions, Budgets, Recurring, GoalsDebts, Categories, Currencies, ImportExport, Settings)"]
    end

    subgraph SVC["Service Layer (AppServices)"]
        FinSvc["FinanceService"]
        CurSvc["CurrencyService"]
        RecSvc["RecurringService"]
        CsvSvc["CsvExcelService"]
        SecSvc["SecurityService"]
        ThemeSvc["ThemeService"]
    end

    subgraph DATA["Data Access Layer (EF Core + SQLite)"]
        DbCtx["AppDbContext"]
        DbInit["DatabaseInitializer"]
        DbFile[("personal_money_manager.db")]
    end

    UI --> SVC
    SVC --> DbCtx
    DbInit --> DbCtx
    DbCtx --> DbFile
```

## 4. Folder Structure
- `src/PersonalMoneyManager/Forms/` — All WinForms `Form` and `UserControl` classes with `*.Designer.cs` files for Visual Studio's drag-and-drop designer.
- `src/PersonalMoneyManager/Models/` — EF Core entity classes mapped to SQLite tables.
- `src/PersonalMoneyManager/Data/` — `AppDbContext` and first-launch database seeding (`DatabaseInitializer`).
- `src/PersonalMoneyManager/Services/` — Core business logic (`AppServices`, `FinanceService`, `CurrencyService`, `RecurringService`, `CsvExcelService`, `SecurityService`, `ThemeService`).
- `docs/` — Architecture, ER schema, UML diagrams, and user guide.
