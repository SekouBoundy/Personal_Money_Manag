# Personal Money Manager — System Architecture (Avalonia UI)

## 1. Overview
**Personal Money Manager** is a fully local, offline-first C# **Avalonia UI** cross-platform desktop application built with **.NET 10 (`net10.0`)**, **Entity Framework Core**, and **SQLite**. It runs natively on **macOS**, **Windows**, and **Linux**.

## 2. Technology Stack
| Layer | Technology | Purpose |
| :--- | :--- | :--- |
| **UI Framework** | Avalonia UI (`11.2.6`) + FluentTheme | Cross-platform native desktop UI (`.axaml` + code-behind) |
| **Charts** | Custom Avalonia `DrawingContext` (`DashboardCharts.cs`) | Zero-dependency vector Bar & Donut charts with Dark/Light support |
| **ORM / Data Access** | Entity Framework Core + SQLite | Local single-file relational database (`personal_money_manager.db`) |
| **Import / Export** | `ClosedXML` + CSV parser | Import & export transactions in `.xlsx` and `.csv` formats |
| **Security** | PBKDF2-SHA256 | Optional local PIN/password lock (`LockWindow`) with 16-byte random salt |
| **IDE** | VS Code / Visual Studio / Rider | Cross-platform debugging (`.vscode/launch.json`) |

## 3. High-Level Architecture Diagram

```mermaid
flowchart TB
    subgraph UI["Presentation Layer (Avalonia Windows & UserControls)"]
        Main["MainWindow (.axaml / .cs)"]
        Lock["LockWindow (.axaml / .cs)"]
        Dash["DashboardView (KPIs & Vector Charts)"]
        Pages["Feature Views (Accounts, Transactions, Budgets, Recurring, GoalsDebts, Categories, Currencies, ImportExport, Settings)"]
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
- `src/PersonalMoneyManager/Views/` — All Avalonia `Window` and `UserControl` views (`.axaml` + `.axaml.cs`) plus `DashboardCharts.cs`.
- `src/PersonalMoneyManager/Models/` — EF Core entity classes mapped to SQLite tables.
- `src/PersonalMoneyManager/Data/` — `AppDbContext` and first-launch database seeding (`DatabaseInitializer`).
- `src/PersonalMoneyManager/Services/` — Core business logic (`AppServices`, `FinanceService`, `CurrencyService`, `RecurringService`, `CsvExcelService`, `SecurityService`, `ThemeService`).
- `docs/` — Architecture, ER schema, UML diagrams, and user guide.
