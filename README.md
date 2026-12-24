# Personal Money Manager (Avalonia UI)

A fully local, offline-first **C# / Avalonia UI** cross-platform desktop application using **Entity Framework Core**, **SQLite**, and **Avalonia vector charts**.

Runs natively on **macOS**, **Windows**, and **Linux** with **.NET 10**.

## Features
- **Income, Expense & Transfer Tracking** with custom categories and search/filtering
- **Multiple Accounts / Wallets** (Cash, Bank, Card, Savings)
- **Multi-Currency Support** — defaults to **USD ($)** with built-in **TRY (₺)** and manual exchange rates
- **Monthly Budgets** per category with threshold alerts (`OK` / `WARNING` / `EXCEEDED`)
- **Dashboard & Vector Charts** — Net balance, monthly income/expense/cashflow KPIs, 6-month bar chart, and category breakdown donut chart
- **Recurring Transactions** — Daily, Weekly, Monthly, or Yearly rules processed automatically
- **Savings Goals & Debt Tracking** — Progress tracking for targets, loans, and repayments
- **CSV & Excel (`.xlsx`) Import / Export** powered by `ClosedXML` with native OS file/folder pickers
- **Optional Local PIN / Password Lock Screen** (`LockWindow`) using salted PBKDF2-SHA256 hashing
- **Dark & Light Themes** toggleable from Settings or the sidebar

## Documentation (School Report / Defense)
- [Architecture Overview](docs/ARCHITECTURE.md)
- [Database Design & ER Diagram](docs/DATABASE_DESIGN.md)
- [UML Diagrams (Use Case, Class, Sequence)](docs/UML_DIAGRAMS.md)
- [User & Setup Guide](docs/USER_GUIDE.md)

## Prerequisites
- **.NET 10 SDK**
- **VS Code** (with C# Dev Kit) or **Visual Studio / JetBrains Rider**

## How to Run
### Option 1 — VS Code
1. Open the repository folder in **VS Code**.
2. Press **F5** (uses `.vscode/launch.json`).

### Option 2 — Terminal
```bash
dotnet run --project src/PersonalMoneyManager/PersonalMoneyManager.csproj
```

## Project Structure
- `src/PersonalMoneyManager/Models/` — Entity models (`Account`, `Transaction`, `Budget`, `Category`, `Currency`, `RecurringTransaction`, `SavingsGoal`, `Debt`, `Setting`)
- `src/PersonalMoneyManager/Data/` — EF Core `AppDbContext` and `DatabaseInitializer` (SQLite)
- `src/PersonalMoneyManager/Services/` — Business logic, currency conversion, CSV/Excel import-export, PBKDF2 security, and theme management
- `src/PersonalMoneyManager/Views/` — Avalonia UI views (`MainWindow`, `LockWindow`, `DashboardView`, `AccountsView`, `TransactionsView`, `BudgetsView`, `RecurringView`, `GoalsDebtsView`, `CategoriesView`, `CurrenciesView`, `ImportExportView`, `SettingsView`)
