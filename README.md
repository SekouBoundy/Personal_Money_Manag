# Personal Money Manager (WinForms)

A fully local, offline-first **C# Windows Forms (`*.Designer.cs`)** desktop application using **Entity Framework Core**, **SQLite**, and **GDI+ charts**.

Designed to open and edit directly inside **Visual Studio Community** (Windows) with full **drag-and-drop WinForms Designer** support on every form and user control.

## Features
- **Income, Expense & Transfer Tracking** with custom categories and search/filtering
- **Multiple Accounts / Wallets** (Cash, Bank, Card, Savings)
- **Multi-Currency Support** — defaults to **USD ($)** with built-in **TRY (₺)** and manual exchange rates
- **Monthly Budgets** per category with threshold alerts (`OK` / `WARNING` / `EXCEEDED`)
- **Dashboard & GDI+ Charts** — Net balance, monthly income/expense/cashflow KPIs, 6-month bar chart, and category breakdown donut chart
- **Recurring Transactions** — Daily, Weekly, Monthly, or Yearly rules processed automatically
- **Savings Goals & Debt Tracking** — Progress tracking for targets, loans, and repayments
- **CSV & Excel (`.xlsx`) Import / Export** powered by `ClosedXML` with native file/folder dialogs
- **Optional Local PIN / Password Lock Screen** (`LockForm`) using salted PBKDF2-SHA256 hashing
- **Dark & Light Themes** toggleable from Settings or the sidebar

## Documentation (School Report / Defense)
- [Architecture Overview](docs/ARCHITECTURE.md)
- [Database Design & ER Diagram](docs/DATABASE_DESIGN.md)
- [UML Diagrams (Use Case, Class, Sequence)](docs/UML_DIAGRAMS.md)
- [User & Setup Guide](docs/USER_GUIDE.md)

## How to Open & Run (Visual Studio Community — Windows)
1. Install the **.NET desktop development** workload in Visual Studio Installer.
2. Double-click `PersonalMoneyManager.sln`.
3. Double-click any form in `Forms/` (e.g., `MainForm.cs`, `DashboardControl.cs`, `LockForm.cs`) to open the **WinForms drag-and-drop Designer** (`*.Designer.cs`).
4. Press **F5** to build and run.
